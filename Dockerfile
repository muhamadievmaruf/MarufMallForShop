# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build-env
WORKDIR /app
COPY . .
RUN dotnet restore MarufMallForShop.csproj
RUN dotnet publish MarufMallForShop.csproj -c Release -o out

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build-env /app/out .
EXPOSE 8080
CMD ["dotnet", "MarufMallForShop.dll"]