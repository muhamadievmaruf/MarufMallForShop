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
        private const int ColorBinsPerChannel = 8;
        private const int GrayBins = 8;
        private const int ThumbSize = 16;
        private const int MetricCount = 8;

        private const int ColorBlockLength = ColorBinsPerChannel * 3;
        private const int GrayBlockOffset = ColorBlockLength;
        private const int ThumbBlockOffset = GrayBlockOffset + GrayBins;
        private const int MetricsBlockOffset = ThumbBlockOffset + ThumbSize * ThumbSize;
        private const int SignatureLength = MetricsBlockOffset + MetricCount;

        // Weighted contribution of each feature block to the final similarity score.
        // Must sum to 1.0. Color and thumbnail carry the most discriminative signal;
        // the flat gray histogram and shape metrics are supporting signals only.
        private const double ColorWeight = 0.35;
        private const double GrayWeight = 0.15;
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
                throw new ArgumentException("Izobrazhenie ne zagruzheno");

            if (dto.Image.Length > MaxUploadBytes)
                throw new ArgumentException("Razmer izobrazheniya ne dolzhen prevyshat 10 MB");

            if (!dto.Image.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Fail dolzhen byt izobrazheniem");

            var limit = Math.Clamp(dto.Limit, 1, 20);
            var queryBytes = await ReadFileAsync(dto.Image, token);

            double[] queryVector;
            try
            {
                queryVector = CreateImageSignature(queryBytes);
            }
            catch (Exception ex)
            {
                throw new ArgumentException("Ne udalos obrabotat izobrazhenie: fail povrezhden ili format ne podderzhivaetsya", ex);
            }

            var minSimilarityPercent = Math.Clamp(dto.MinSimilarityPercent, 0, 100);
            var images = await _imageSearchRepository.GetIndexedImagesAsync(SignatureLength, token);

            return images
                .Select(image => new ImageSearchResultDto
                {
                    ProductId = image.ProductId,
                    ObjectName = image.ProductName,
                    Price = image.Price,
                    PhotoUrl = image.PhotoUrl,
                    CategoryId = image.CategoryId,
                    ParentCategoryId = image.ParentCategoryId,
                    SimilarityPercent = Math.Round(WeightedSimilarity(queryVector, image.Signature) * 100, 2)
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
                        if (imageBytes == null)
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

        private static double[] CreateImageSignature(byte[] bytes)
        {
            using var image = Image.Load<Rgba32>(bytes);
            image.Mutate(x => x.AutoOrient());

            var bounds = DetectObjectBounds(image);
            using var cropped = image.Clone(x => x.Crop(bounds).Resize(ThumbSize, ThumbSize));
            var signature = new double[SignatureLength];

            var pixelCount = 0;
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
                        var saturation = CalculateSaturation(r, g, b);

                        signature[GetBin(pixel.R, ColorBinsPerChannel)]++;
                        signature[ColorBinsPerChannel + GetBin(pixel.G, ColorBinsPerChannel)]++;
                        signature[ColorBinsPerChannel * 2 + GetBin(pixel.B, ColorBinsPerChannel)]++;
                        signature[GrayBlockOffset + GetBin((byte)Math.Round(brightness * 255), GrayBins)]++;
                        signature[ThumbBlockOffset + (y * ThumbSize) + x] = brightness;

                        sumBrightness += brightness;
                        sumSaturation += saturation;
                        if (brightness < 0.28)
                            darkCount++;
                        if (brightness > 0.78)
                            lightCount++;
                        pixelCount++;
                    }
                }
            });

            var histogramLength = ColorBlockLength + GrayBins;
            for (var i = 0; i < histogramLength; i++)
                signature[i] /= Math.Max(pixelCount, 1);

            signature[MetricsBlockOffset] = bounds.Width / (double)image.Width;
            signature[MetricsBlockOffset + 1] = bounds.Height / (double)image.Height;
            signature[MetricsBlockOffset + 2] = bounds.Width / (double)Math.Max(bounds.Height, 1);
            signature[MetricsBlockOffset + 3] = (bounds.Width * bounds.Height) / (double)(image.Width * image.Height);
            signature[MetricsBlockOffset + 4] = sumBrightness / Math.Max(pixelCount, 1);
            signature[MetricsBlockOffset + 5] = sumSaturation / Math.Max(pixelCount, 1);
            signature[MetricsBlockOffset + 6] = darkCount / (double)Math.Max(pixelCount, 1);
            signature[MetricsBlockOffset + 7] = lightCount / (double)Math.Max(pixelCount, 1);

            return signature;
        }

        private static Rectangle DetectObjectBounds(Image<Rgba32> image)
        {
            var background = EstimateBackgroundColor(image);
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
                        if (ColorDistance(row[x], background) < 0.16)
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
                return new Rectangle(0, 0, image.Width, image.Height);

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
                return new Rectangle(
                    marginX,
                    marginY,
                    Math.Max(1, image.Width - (2 * marginX)),
                    Math.Max(1, image.Height - (2 * marginY)));
            }

            var paddingX = Math.Max(2, (maxX - minX + 1) / 20);
            var paddingY = Math.Max(2, (maxY - minY + 1) / 20);
            minX = Math.Max(0, minX - paddingX);
            minY = Math.Max(0, minY - paddingY);
            maxX = Math.Min(image.Width - 1, maxX + paddingX);
            maxY = Math.Min(image.Height - 1, maxY + paddingY);

            return new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        /// <summary>
        /// Estimates background color by sampling pixels along the entire border of the
        /// image (not just the 4 corners) and taking the per-channel median. This is far
        /// more robust to a stray watermark, shadow, or gradient near a single corner
        /// than averaging just 4 pixels.
        /// </summary>
        private static Rgba32 EstimateBackgroundColor(Image<Rgba32> image)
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

            return new Rgba32(Median(reds), Median(greens), Median(blues));
        }

        private static byte Median(List<byte> values)
        {
            values.Sort();
            return values[values.Count / 2];
        }

        private static int GetBin(byte value, int bins)
        {
            return Math.Min(value * bins / 256, bins - 1);
        }

        private static double CalculateSaturation(double r, double g, double b)
        {
            var max = Math.Max(r, Math.Max(g, b));
            var min = Math.Min(r, Math.Min(g, b));
            return max == 0 ? 0 : (max - min) / max;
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
        /// (color histogram, gray histogram, thumbnail, shape metrics) independently,
        /// then combining them with fixed weights. This avoids the flat-vector bug
        /// where the 256-dimensional thumbnail block silently dominated every result
        /// regardless of color or shape.
        ///
        /// The thumbnail block specifically uses MEAN-CENTERED cosine similarity
        /// (equivalent to Pearson correlation) rather than plain cosine similarity.
        /// Plain cosine on raw, non-negative brightness values is dominated by the
        /// *shared average brightness* between two images (e.g. two unrelated products
        /// both photographed on a white background), which produced high similarity
        /// scores for visually unrelated items. Centering removes that shared offset
        /// and scores the actual light/dark *pattern* instead.
        /// </summary>
        private static double WeightedSimilarity(double[] query, double[] candidate)
        {
            if (query.Length < SignatureLength || candidate.Length < SignatureLength)
                return 0;

            var colorSim = CosineSimilarity(query, candidate, 0, ColorBlockLength);
            var graySim = CosineSimilarity(query, candidate, GrayBlockOffset, GrayBins);
            var thumbSim = CenteredCosineSimilarity(query, candidate, ThumbBlockOffset, ThumbSize * ThumbSize);
            var metricSim = CosineSimilarity(query, candidate, MetricsBlockOffset, MetricCount);

            return (colorSim * ColorWeight)
                 + (graySim * GrayWeight)
                 + (thumbSim * ThumbWeight)
                 + (metricSim * MetricWeight);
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
        /// Same as CosineSimilarity, but subtracts each vector's own mean over the
        /// block first. This is mathematically Pearson correlation. Use it for blocks
        /// whose values share a common baseline/offset across unrelated samples (e.g.
        /// raw brightness of a downsampled thumbnail, where "mostly bright because of
        /// a white studio background" is common to nearly every product photo and
        /// should NOT count as similarity).
        /// </summary>
        private static double CenteredCosineSimilarity(double[] left, double[] right, int offset, int length)
        {
            double leftMean = 0;
            double rightMean = 0;

            for (var i = offset; i < offset + length; i++)
            {
                leftMean += left[i];
                rightMean += right[i];
            }
            leftMean /= length;
            rightMean /= length;

            double dot = 0;
            double leftLength = 0;
            double rightLength = 0;

            for (var i = offset; i < offset + length; i++)
            {
                var l = left[i] - leftMean;
                var r = right[i] - rightMean;
                dot += l * r;
                leftLength += l * l;
                rightLength += r * r;
            }

            if (leftLength == 0 || rightLength == 0)
                return 0;

            return dot / (Math.Sqrt(leftLength) * Math.Sqrt(rightLength));
        }
    }
}