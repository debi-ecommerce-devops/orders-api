# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files for layer caching
COPY ["eCommerce.API/eCommerce.API.csproj", "eCommerce.API/"]
COPY ["eCommerce.BLL/eCommerce.BLL.csproj", "eCommerce.BLL/"]
COPY ["eCommerce.DAL/eCommerce.DAL.csproj", "eCommerce.DAL/"]

RUN dotnet restore "eCommerce.API/eCommerce.API.csproj"

# Copy source and publish
COPY . .
WORKDIR "/src/eCommerce.API"
RUN dotnet publish "eCommerce.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime Stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

USER $APP_UID

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "eCommerce.API.dll"]
