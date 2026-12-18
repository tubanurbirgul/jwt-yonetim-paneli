# ---------- Derleme ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS derleme
WORKDIR /src

# Önce sadece proje ve paket sürüm dosyaları: bağımlılıklar değişmedikçe restore katmanı önbellekten gelir
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/YonetimPaneli/YonetimPaneli.csproj src/YonetimPaneli/
RUN dotnet restore src/YonetimPaneli/YonetimPaneli.csproj

COPY src/ src/
RUN dotnet publish src/YonetimPaneli/YonetimPaneli.csproj \
    -c Release -o /app --no-restore /p:UseAppHost=false

# ---------- Çalışma zamanı ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS calisma
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Root olmayan kullanıcıyla çalış (imajda hazır gelir)
USER $APP_UID

COPY --from=derleme /app .
ENTRYPOINT ["dotnet", "YonetimPaneli.dll"]
