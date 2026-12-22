FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY MarketFiyatlari/ MarketFiyatlari/
COPY AkilliYemekTarifOneriSistemi/AkilliYemekTarifOneriSistemi.csproj AkilliYemekTarifOneriSistemi/
RUN dotnet restore AkilliYemekTarifOneriSistemi/AkilliYemekTarifOneriSistemi.csproj
COPY AkilliYemekTarifOneriSistemi/ AkilliYemekTarifOneriSistemi/
RUN dotnet publish AkilliYemekTarifOneriSistemi/AkilliYemekTarifOneriSistemi.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir -p /keys /app/wwwroot/images/tarif && chown -R $APP_UID /keys /app/wwwroot/uploads /app/wwwroot/images/tarif
ENV ASPNETCORE_URLS=http://+:8080 HttpsRedirect=false DataProtection__KeysPath=/keys
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "AkilliYemekTarifOneriSistemi.dll"]
