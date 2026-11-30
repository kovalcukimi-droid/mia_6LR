FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY MIA_API_4LR.csproj ./
RUN dotnet restore MIA_API_4LR.csproj

COPY . ./
RUN dotnet publish MIA_API_4LR.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
ENTRYPOINT ["dotnet", "MIA_API_4LR.dll"]
