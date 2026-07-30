using MarufMallForShop.Dtos.ImageSearch;
using MarufMallForShop.Repositories;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace MarufMallForShop.Services
{
    public class ImageSearchService
    {
        private const int MaxUploadBytes = 10 * 1024 * 1024;

        // Joint HSV color histogram. Using a JOINT histogram (one bin per
        // Hue x Saturation x Value combination actually observed in a pixel)
        // instead of three independent per-channel histograms fixes a real bug:
        // independent R/G/B histograms can make two completely different colors
        // (e.g. bright yellow vs bright purple) look similar, because they only
        // compare "how much red overall" and "how much blue overall" separately,
        // never which colors actually occurred together in the same pixel.
        private const int HueBins = 12;
        private const int SaturationBins = 4;
        private const int ValueBins = 4;
        private const int JointColorBins = HueBins * SaturationBins * ValueBins; // 192

        // Independent brightness (luma) histogram. Kept as a cheap, low-weight
        // supporting signal for overall exposure, separate from the color block.
        private const int GrayBins = 8;

        private const int ThumbSize = 16;
        private const int ThumbChannels = 3; // color thumbnail (R,G,B), not grayscale
        private const int MetricCount = 8;

        private const int ColorBlockLength = JointColorBins;
        private const int GrayBlockOffset = ColorBlockLength;
        private const int ThumbBlockOffset = GrayBlockOffset + GrayBins;
        private const int ThumbBlockLength = ThumbSize * ThumbSize * ThumbChannels;
        private const int MetricsBlockOffset = ThumbBlockOffset + ThumbBlockLength;
        private const int SignatureLength = MetricsBlockOffset + MetricCount;

        // Weighted contribution of each feature block to the final similarity score.
        // Must sum to 1.0. Joint color histogram and the color thumbnail carry the
        // most discriminative signal; the flat gray histogram and shape metrics are
        // supporting signals only.
        private const double ColorWeight = 0.40;
        private const double GrayWeight = 0.10;
        private const double ThumbWeight = 0.35;
        private const double MetricWeight = 0.15;

        // Maximum number of images downloaded/processed concurrently during indexing.
        private const int IndexingConcurrency = 8;

        // If the "foreground" detected by DetectObjectBounds covers more than this
        // fraction of the frame, background separation almost certainly failed
        // (busy/textured/gradient background), and cropping to it would just include
        // noise instead of removing it. In that case we fall back to a conservative
        // center crop instead of trusting the bounds.
        private const double MaxTrustedForegroundRatio = 0.92;

        // Bounds for the adaptive foreground-detection threshold (see
        // EstimateBackgroundColor). A perfectly flat studio background yields a
        // tiny measured variability, so we still floor the threshold to avoid
        // treating JPEG compression noise as foreground; a busy/textured
        // background yields high measured variability, so we cap the threshold
        // to avoid it growing so wide that real objects get swallowed into "background".
        private const double MinForegroundThreshold = 0.05;
        private const double MaxForegroundThreshold = 0.35;

        // Magic-byte signatures for the image formats we accept. Checked before
        // handing bytes to ImageSharp so we can reject obviously-not-an-image
        // uploads immediately with a precise error, instead of relying solely on
        // the decode step throwing (which still happens as a second line of
        // defense for corrupt files that happen to start with a valid header).
        private static readonly (byte[] Signature, int Offset)[] KnownImageSignatures =
        {
            (new byte[] { 0xFF, 0xD8, 0xFF }, 0),                                   // JPEG
            (new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, 0),     // PNG
            (new byte[] { 0x47, 0x49, 0x46, 0x38 }, 0),                             // GIF87a/89a
            (new byte[] { 0x42, 0x4D }, 0),                                         // BMP
            (new byte[] { 0x52, 0x49, 0x46, 0x46 }, 0),                             // RIFF (WEBP container, checked further below)
        };

        private readonly ImageSearchRepository _imageSearchRepository;
        private readonly HttpClient _httpClient;

        public ImageSearchService(ImageSearchRepository imageSearchRepository, HttpClient httpClient)
        {
            _imageSearchRepository = imageSearchRepository;
            _httpClient = httpClient;
        }

        /// <summary>
        /// Searches already-indexed images for visual similarity to the uploaded image.
        /// NOTE: this method intentionally does NOT trigger indexing. Indexing is
        /// expected to run out-of-band (background service / on photo upload / via
        /// the rebuild-index endpoint), so that a user's search request never pays the
        /// cost of downloading and processing every unindexed product photo.
        /// </summary>
        public async Task<List<ImageSearchResultDto>> SearchAsync(ImageSearchRequestDto dto, CancellationToken token = default)
        {
            if (dto.Image == null || dto.Image.Length == 0)
                throw new ArgumentException("»зображение не загружено");

            if (dto.Image.Length > MaxUploadBytes)
                throw new ArgumentException("–азмер изображени€ не должен превышать 10 MB");

            if (!dto.Image.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("‘айл должен быть изображением");

            var limit = Math.Clamp(dto.Limit, 1, 20);
            var queryBytes = await ReadFileAsync(dto.Image, token);

            if (!LooksLikeSupportedImage(queryBytes))
                throw new ArgumentException("‘айл должен быть изображением поддерживаемого формата (JPEG, PNG, GIF, BMP, WEBP)");

            double[] queryVector;
            try
            {
                queryVector = CreateImageSignature(queryBytes);
            }
            catch (Exception ex)
            {
                throw new ArgumentException("Ќе удалось обработать изображение: файл повреждЄн или формат не поддерживаетс€", ex);
            }

            var minSimilarityPercent = Math.Clamp(dto.MinSimilarityPercent, 0, 100);
            var images = await _imageSearchRepository.GetIndexedImagesAsync(SignatureLength, token);

            return images
                .Select(image =>
                {
                    var breakdown = ComputeSimilarityBreakdown(queryVector, image.Signature);
                    return new ImageSearchResultDto
                    {
                        ProductId = image.ProductId,
                        ObjectName = image.ProductName,
                        Price = image.Price,
                        PhotoUrl = image.PhotoUrl,
                        CategoryId = image.CategoryId,
                        ParentCategoryId = image.ParentCategoryId,
                        SimilarityPercent = Math.Round(breakdown.Total * 100, 2),
                        // TEMPORARY DEBUG FIELD Ч remove once the similarity-scoring
                        // issue is diagnosed. Only populated when dto.Debug is true,
                        // so it never appears in normal production responses.
                        //Debug = dto.Debug
                        //    ? new SimilarityBreakdownDto
                        //    {
                        //        ColorSim = Math.Round(breakdown.ColorSim, 4),
                        //        GraySim = Math.Round(breakdown.GraySim, 4),
                        //        ThumbSim = Math.Round(breakdown.ThumbSim, 4),
                        //        MetricSim = Math.Round(breakdown.MetricSim, 4)
                        ////    }
                        //    : null
                    };
                })
                .Where(x => x.SimilarityPercent >= minSimilarityPercent)
                .GroupBy(x => x.ProductId)
                .Select(x => x.OrderByDescending(y => y.SimilarityPercent).First())
                .OrderByDescending(x => x.SimilarityPercent)
                .Take(limit)
                .ToList();
        }

        /// <summary>
        /// Indexes every product photo that is missing or stale. Safe to call
        /// concurrently from a background job or an authorized admin endpoint;
        /// downloads/processes images in parallel (bounded) and never lets a single
        /// bad image abort the whole run.
        ///
        /// NOTE: because SignatureLength changed (new joint-color / color-thumbnail
        /// layout), every previously-indexed row now has a mismatched array length
        /// and will automatically be picked up here again by
        /// GetImagesWithoutFeaturesAsync's `array_length(...) <> @SignatureLength`
        /// check Ч no manual migration needed, just run this endpoint once.
        /// </summary>
        public async Task<RebuildIndexResultDto> RebuildIndexAsync(CancellationToken token = default)
        {
            var images = await _imageSearchRepository.GetImagesWithoutFeaturesAsync(SignatureLength, token);

            var indexedCount = 0;
            var failedCount = 0;
            var lockObj = new object();

            await Parallel.ForEachAsync(
                images,
                new ParallelOptions { MaxDegreeOfParallelism = IndexingConcurrency, CancellationToken = token },
                async (image, ct) =>
                {
                    try
                    {
                        var imageBytes = await DownloadImageAsync(image.PhotoUrl, ct);
                        if (imageBytes == null || !LooksLikeSupportedImage(imageBytes))
                        {
                            lock (lockObj) failedCount++;
                            return;
                        }

                        var signature = CreateImageSignature(imageBytes);
                        await _imageSearchRepository.UpsertFeatureAsync(image.ProductPhotoId, image.PhotoUrl, signature, ct);

                        lock (lockObj) indexedCount++;
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch
                    {
                        // One corrupt/unsupported photo must not abort indexing of the rest.
                        lock (lockObj) failedCount++;
                    }
                });

            return new RebuildIndexResultDto
            {
                IndexedCount = indexedCount,
                FailedCount = failedCount,
                TotalCandidates = images.Count
            };
        }

        private static async Task<byte[]> ReadFileAsync(IFormFile file, CancellationToken token)
        {
            await using var stream = file.OpenReadStream();
            using var memoryStream = new MemoryStream();
            await stream.CopyToAsync(memoryStream, token);
            return memoryStream.ToArray();
        }

        private async Task<byte[]?> DownloadImageAsync(string url, CancellationToken token)
        {
            try
            {
                using var response = await _httpClient.GetAsync(url, token);
                if (!response.IsSuccessStatusCode)
                    return null;

                return await response.Content.ReadAsByteArrayAsync(token);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Checks the actual file bytes against known image format signatures
        /// (magic bytes), independent of any client-supplied Content-Type header.
        /// This is a cheap pre-check before the (more expensive) full decode in
        /// CreateImageSignature, and gives a precise, user-facing error instead of
        /// a generic decode failure for obviously-wrong uploads.
        /// </summary>
        private static bool LooksLikeSupportedImage(byte[] bytes)
        {
            foreach (var (signature, offset) in KnownImageSignatures)
            {
                if (bytes.Length < offset + signature.Length)
                    continue;

                var matches = true;
                for (var i = 0; i < signature.Length; i++)
                {
                    if (bytes[offset + i] != signature[i])
                    {
                        matches = false;
                        break;
                    }
                }

                if (!matches)
                    continue;

                // RIFF alone isn't enough to confirm WEBP (AVI/WAV share the same
                // container prefix) Ч also require the "WEBP" tag at offset 8.
                if (signature.Length == 4 && signature[0] == 0x52 && signature[1] == 0x49)
                {
                    if (bytes.Length < 12)
                        continue;

                    if (bytes[8] != 0x57 || bytes[9] != 0x45 || bytes[10] != 0x42 || bytes[11] != 0x50)
                        continue;
                }

                return true;
            }

            return false;
        }

        private static double[] CreateImageSignature(byte[] bytes)
        {
            using var image = Image.Load<Rgba32>(bytes);
            image.Mutate(x => x.AutoOrient());

            var (bounds, background, threshold) = DetectObjectBounds(image);
            using var cropped = image.Clone(x => x.Crop(bounds).Resize(ThumbSize, ThumbSize));
            var signature = new double[SignatureLength];

            // Only pixels classified as OBJECT (not leftover background still present
            // inside the rectangular crop Ч unavoidable for non-rectangular objects
            // like a shoe or a person, which leave background in the corners of any
            // bounding rectangle) feed the color and gray histograms and the
            // brightness/saturation metrics below. Without this split, two completely
            // different products photographed on the same kind of plain studio
            // background end up with artificially similar histograms, because the
            // shared background pixels dominate the bins regardless of the actual
            // product. The thumbnail block still uses every pixel Ч its own
            // per-channel mean-centering already discounts a shared background
            // baseline there.
            var foregroundPixelCount = 0;
            var sumBrightness = 0d;
            var sumSaturation = 0d;
            var darkCount = 0;
            var lightCount = 0;

            cropped.ProcessPixelRows(accessor =>
            {
                for (var y = 0; y < accessor.Height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (var x = 0; x < row.Length; x++)
                    {
                        var pixel = row[x];
                        var r = pixel.R / 255d;
                        var g = pixel.G / 255d;
                        var b = pixel.B / 255d;
                        var brightness = (0.299 * r) + (0.587 * g) + (0.114 * b);
                        var (hue, saturation, value) = RgbToHsv(r, g, b);

                        var thumbBase = ThumbBlockOffset + ((y * ThumbSize) + x) * ThumbChannels;
                        signature[thumbBase] = r;
                        signature[thumbBase + 1] = g;
                        signature[thumbBase + 2] = b;

                        var isForeground = ColorDistance(pixel, background) >= threshold;
                        if (isForeground)
                        {
                            var hueBin = GetUnitBin(hue / 360d, HueBins);
                            var satBin = GetUnitBin(saturation, SaturationBins);
                            var valBin = GetUnitBin(value, ValueBins);
                            var jointBin = (hueBin * SaturationBins * ValueBins) + (satBin * ValueBins) + valBin;
                            signature[jointBin]++;

                            signature[GrayBlockOffset + GetUnitBin(brightness, GrayBins)]++;

                            sumBrightness += brightness;
                            sumSaturation += saturation;
                            if (brightness < 0.28)
                                darkCount++;
                            if (brightness > 0.78)
                                lightCount++;
                            foregroundPixelCount++;
                        }
                    }
                }
            });

            // Degenerate fallback: if literally every pixel of the crop got classified
            // as background (shouldn't normally happen since DetectObjectBounds already
            // guards against a fully-background crop), avoid an all-zero histogram by
            // falling back to a count of 1 instead of dividing by zero.
            var effectiveForegroundCount = Math.Max(foregroundPixelCount, 1);

            for (var i = 0; i < ColorBlockLength + GrayBins; i++)
                signature[i] /= effectiveForegroundCount;

            signature[MetricsBlockOffset] = bounds.Width / (double)image.Width;
            signature[MetricsBlockOffset + 1] = bounds.Height / (double)image.Height;
            signature[MetricsBlockOffset + 2] = bounds.Width / (double)Math.Max(bounds.Height, 1);
            signature[MetricsBlockOffset + 3] = (bounds.Width * bounds.Height) / (double)(image.Width * image.Height);
            signature[MetricsBlockOffset + 4] = sumBrightness / effectiveForegroundCount;
            signature[MetricsBlockOffset + 5] = sumSaturation / effectiveForegroundCount;
            signature[MetricsBlockOffset + 6] = darkCount / (double)effectiveForegroundCount;
            signature[MetricsBlockOffset + 7] = lightCount / (double)effectiveForegroundCount;

            return signature;
        }

        private static (Rectangle Bounds, Rgba32 Background, double Threshold) DetectObjectBounds(Image<Rgba32> image)
        {
            var (background, threshold) = EstimateBackgroundColor(image);
            var minX = image.Width;
            var minY = image.Height;
            var maxX = -1;
            var maxY = -1;
            var foregroundPixels = 0;

            image.ProcessPixelRows(accessor =>
            {
                for (var y = 0; y < accessor.Height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (var x = 0; x < row.Length; x++)
                    {
                        if (ColorDistance(row[x], background) < threshold)
                            continue;

                        foregroundPixels++;
                        minX = Math.Min(minX, x);
                        minY = Math.Min(minY, y);
                        maxX = Math.Max(maxX, x);
                        maxY = Math.Max(maxY, y);
                    }
                }
            });

            var totalPixels = image.Width * image.Height;

            // Nothing distinguishable from the background at all -> genuinely flat image,
            // full frame is the best we can do.
            if (maxX < minX || maxY < minY)
                return (new Rectangle(0, 0, image.Width, image.Height), background, threshold);

            // If almost every pixel was classified as "foreground", background separation
            // failed (busy/textured/gradient background, or a photo with no flat border at
            // all) rather than the object genuinely filling the frame. Trusting these bounds
            // just means the crop == the noisy full image, which then pollutes the thumbnail
            // and shape-metric blocks with background instead of removing it. Fall back to a
            // conservative center crop (trim a fixed margin) instead, which at least removes
            // some border noise without pretending we found the object.
            if (foregroundPixels / (double)totalPixels > MaxTrustedForegroundRatio)
            {
                var marginX = image.Width / 10;
                var marginY = image.Height / 10;
                return (new Rectangle(
                    marginX,
                    marginY,
                    Math.Max(1, image.Width - (2 * marginX)),
                    Math.Max(1, image.Height - (2 * marginY))), background, threshold);
            }

            var paddingX = Math.Max(2, (maxX - minX + 1) / 20);
            var paddingY = Math.Max(2, (maxY - minY + 1) / 20);
            minX = Math.Max(0, minX - paddingX);
            minY = Math.Max(0, minY - paddingY);
            maxX = Math.Min(image.Width - 1, maxX + paddingX);
            maxY = Math.Min(image.Height - 1, maxY + paddingY);

            return (new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1), background, threshold);
        }

        /// <summary>
        /// Estimates background color by sampling pixels along the entire border of the
        /// image (not just the 4 corners) and taking the per-channel median, then also
        /// derives an ADAPTIVE foreground-detection threshold from how much those same
        /// border samples actually vary around that median.
        ///
        /// Previously the threshold was a fixed constant (0.16), which meant: a clean,
        /// perfectly flat studio background and a busy/textured/gradient background were
        /// treated identically. That is wrong in both directions Ч a flat background can
        /// safely use a tighter threshold to also capture subtle low-contrast object edges,
        /// while a noisy/textured background needs a wider threshold or its own natural
        /// variation gets misclassified as "foreground" (which is exactly the case
        /// MaxTrustedForegroundRatio has to fall back for). Deriving the threshold from the
        /// measured border variability (mean absolute deviation from the median color)
        /// makes both cases behave better without needing two different code paths.
        /// </summary>
        private static (Rgba32 Background, double Threshold) EstimateBackgroundColor(Image<Rgba32> image)
        {
            var width = image.Width;
            var height = image.Height;
            var step = Math.Max(1, Math.Min(width, height) / 32);

            var reds = new List<byte>();
            var greens = new List<byte>();
            var blues = new List<byte>();

            void Sample(int x, int y)
            {
                var pixel = image[x, y];
                reds.Add(pixel.R);
                greens.Add(pixel.G);
                blues.Add(pixel.B);
            }

            for (var x = 0; x < width; x += step)
            {
                Sample(x, 0);
                Sample(x, height - 1);
            }

            for (var y = 0; y < height; y += step)
            {
                Sample(0, y);
                Sample(width - 1, y);
            }

            var background = new Rgba32(Median(reds), Median(greens), Median(blues));

            var deviationSum = 0d;
            for (var i = 0; i < reds.Count; i++)
            {
                var sample = new Rgba32(reds[i], greens[i], blues[i]);
                deviationSum += ColorDistance(sample, background);
            }
            var meanAbsoluteDeviation = deviationSum / Math.Max(reds.Count, 1);

            // Scale factor chosen so a near-flat background (MAD close to 0, e.g. plain
            // white studio backdrop) lands near MinForegroundThreshold, and a visibly
            // textured/gradient background lands near MaxForegroundThreshold.
            var threshold = Math.Clamp(meanAbsoluteDeviation * 3.0, MinForegroundThreshold, MaxForegroundThreshold);

            return (background, threshold);
        }

        private static byte Median(List<byte> values)
        {
            values.Sort();
            return values[values.Count / 2];
        }

        /// <summary>
        /// Bins a value already normalized to [0, 1) (or clamped into that range)
        /// into one of `bins` buckets. Used for hue/saturation/value/brightness,
        /// which are all computed as doubles rather than raw bytes.
        /// </summary>
        private static int GetUnitBin(double value, int bins)
        {
            var clamped = Math.Clamp(value, 0d, 0.999999);
            return (int)(clamped * bins);
        }

        /// <summary>
        /// Converts RGB (each channel in [0,1]) to HSV. Hue is returned in
        /// degrees [0, 360); Saturation and Value are in [0, 1].
        /// </summary>
        private static (double Hue, double Saturation, double Value) RgbToHsv(double r, double g, double b)
        {
            var max = Math.Max(r, Math.Max(g, b));
            var min = Math.Min(r, Math.Min(g, b));
            var delta = max - min;

            double hue;
            if (delta < 1e-9)
                hue = 0;
            else if (max == r)
                hue = 60 * (((g - b) / delta) % 6);
            else if (max == g)
                hue = 60 * (((b - r) / delta) + 2);
            else
                hue = 60 * (((r - g) / delta) + 4);

            if (hue < 0)
                hue += 360;

            var saturation = max < 1e-9 ? 0 : delta / max;
            var value = max;

            return (hue, saturation, value);
        }

        private static double ColorDistance(Rgba32 left, Rgba32 right)
        {
            var r = (left.R - right.R) / 255d;
            var g = (left.G - right.G) / 255d;
            var b = (left.B - right.B) / 255d;
            return Math.Sqrt((r * r) + (g * g) + (b * b));
        }

        /// <summary>
        /// Computes a weighted similarity score by comparing each feature block
        /// (joint color histogram, gray histogram, color thumbnail, shape metrics)
        /// independently, then combining them with fixed weights. This avoids the
        /// flat-vector bug where one block silently dominated every result
        /// regardless of the others.
        ///
        /// The thumbnail block specifically uses MEAN-CENTERED cosine similarity,
        /// computed separately per color channel (equivalent to a per-channel
        /// Pearson correlation). Plain cosine on raw, non-negative channel values
        /// is dominated by *shared average brightness/color* between two images
        /// (e.g. two unrelated products both photographed on a white background),
        /// which produced high similarity scores for visually unrelated items.
        /// Centering removes that shared per-channel offset and scores the actual
        /// color/light pattern instead.
        /// </summary>
        private static double WeightedSimilarity(double[] query, double[] candidate)
        {
            return ComputeSimilarityBreakdown(query, candidate).Total;
        }

        /// <summary>
        /// TEMPORARY DIAGNOSTIC METHOD Ч computes each similarity block separately
        /// so we can see, per candidate, which block (color / gray / thumbnail /
        /// shape metrics) is responsible for an unexpectedly high or low score.
        /// Once the scoring issue is understood and fixed, this can be collapsed
        /// back into WeightedSimilarity and the SimilarityBreakdownDto/Debug flag
        /// removed from the DTOs and controller.
        /// </summary>
        private static (double Total, double ColorSim, double GraySim, double ThumbSim, double MetricSim) ComputeSimilarityBreakdown(
            double[] query, double[] candidate)
        {
            if (query.Length < SignatureLength || candidate.Length < SignatureLength)
                return (0, 0, 0, 0, 0);

            var colorSim = CosineSimilarity(query, candidate, 0, ColorBlockLength);
            var graySim = CosineSimilarity(query, candidate, GrayBlockOffset, GrayBins);
            var thumbSim = CenteredCosineSimilarityPerChannel(query, candidate, ThumbBlockOffset, ThumbSize * ThumbSize, ThumbChannels);
            var metricSim = CosineSimilarity(query, candidate, MetricsBlockOffset, MetricCount);

            var total = (colorSim * ColorWeight)
                      + (graySim * GrayWeight)
                      + (thumbSim * ThumbWeight)
                      + (metricSim * MetricWeight);

            return (total, colorSim, graySim, thumbSim, metricSim);
        }

        private static double CosineSimilarity(double[] left, double[] right, int offset, int length)
        {
            double dot = 0;
            double leftLength = 0;
            double rightLength = 0;

            for (var i = offset; i < offset + length; i++)
            {
                dot += left[i] * right[i];
                leftLength += left[i] * left[i];
                rightLength += right[i] * right[i];
            }

            if (leftLength == 0 || rightLength == 0)
                return 0;

            return dot / (Math.Sqrt(leftLength) * Math.Sqrt(rightLength));
        }

        /// <summary>
        /// Same idea as CosineSimilarity, but the block is interleaved per-pixel
        /// channel data (e.g. R,G,B,R,G,B,...) and each channel's own mean is
        /// subtracted independently before comparing. Centering per channel (rather
        /// than one shared mean across all channels) correctly removes a shared
        /// per-channel baseline Ч e.g. "this photo's white balance skews slightly
        /// warm" Ч without bleeding one channel's offset into another.
        /// </summary>
        private static double CenteredCosineSimilarityPerChannel(double[] left, double[] right, int offset, int pixelCount, int channels)
        {
            var leftMeans = new double[channels];
            var rightMeans = new double[channels];

            for (var p = 0; p < pixelCount; p++)
            {
                for (var c = 0; c < channels; c++)
                {
                    var idx = offset + (p * channels) + c;
                    leftMeans[c] += left[idx];
                    rightMeans[c] += right[idx];
                }
            }
            for (var c = 0; c < channels; c++)
            {
                leftMeans[c] /= pixelCount;
                rightMeans[c] /= pixelCount;
            }

            double dot = 0;
            double leftLength = 0;
            double rightLength = 0;

            for (var p = 0; p < pixelCount; p++)
            {
                for (var c = 0; c < channels; c++)
                {
                    var idx = offset + (p * channels) + c;
                    var l = left[idx] - leftMeans[c];
                    var r = right[idx] - rightMeans[c];
                    dot += l * r;
                    leftLength += l * l;
                    rightLength += r * r;
                }
            }

            if (leftLength == 0 || rightLength == 0)
                return 0;

            return dot / (Math.Sqrt(leftLength) * Math.Sqrt(rightLength));
        }
    }
}