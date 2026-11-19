# KampüsBul API – çok aşamalı Docker derlemesi (.NET 10 LTS)
# Derleme bağlamı: backend/

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS derleme
WORKDIR /src

# Önce yalnızca proje dosyaları: paket geri yüklemesi katman önbelleğinden yararlanır.
COPY global.json nuget.config Directory.Build.props Directory.Packages.props ./
COPY src/KampusBul.Entity/KampusBul.Entity.csproj src/KampusBul.Entity/
COPY src/KampusBul.DataAccess/KampusBul.DataAccess.csproj src/KampusBul.DataAccess/
COPY src/KampusBul.Business/KampusBul.Business.csproj src/KampusBul.Business/
COPY src/KampusBul.API/KampusBul.API.csproj src/KampusBul.API/
RUN dotnet restore src/KampusBul.API/KampusBul.API.csproj

COPY src/ src/
RUN dotnet publish src/KampusBul.API/KampusBul.API.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS calisma
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Depolama__Klasor=/veri/yuklemeler \
    VeriKoruma__Klasor=/veri/anahtarlar \
    DOTNET_CLI_TELEMETRY_OPTOUT=1
RUN mkdir -p /veri/yuklemeler /veri/anahtarlar && chown -R $APP_UID /veri
COPY --from=derleme /app .
# Kök olmayan kullanıcıyla çalış
USER $APP_UID
VOLUME ["/veri"]
EXPOSE 8080
ENTRYPOINT ["dotnet", "KampusBul.API.dll"]
