FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["src/api/product/MCart.Services.Product.API/MCart.Services.Product.Web.API.csproj", "src/api/product/MCart.Services.Product.API/"]
COPY ["src/api/product/MCart.Services.Product.Data/MCart.Services.Product.Data.csproj", "src/api/product/MCart.Services.Product.Data/"]
COPY ["src/api/product/MCart.Services.Product.DTOs/MCart.Services.Product.DTOs.csproj", "src/api/product/MCart.Services.Product.DTOs/"]
COPY ["src/api/product/MCart.Services.Product.Services/MCart.Services.Product.Services.csproj", "src/api/product/MCart.Services.Product.Services/"]
COPY ["src/api/product/MCart.Services.Product.Shared/MCart.Services.Product.Shared.csproj", "src/api/product/MCart.Services.Product.Shared/"]
COPY ["src/api/product/MCart.Services.Product.Utils/MCart.Services.Product.Utils.csproj", "src/api/product/MCart.Services.Product.Utils/"]

RUN dotnet restore "./src/api/product/MCart.Services.Product.API/MCart.Services.Product.Web.API.csproj"


COPY . .
WORKDIR "/src/src/api/product/MCart.Services.Product.API"

RUN dotnet build "./MCart.Services.Product.Web.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./MCart.Services.Product.Web.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
USER root
RUN apt-get update && \
	apt-get install -y libgssapi-krb5-2 && \
	rm -rf /var/lib/apt/lists/*
USER $APP_UID
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "MCart.Services.Product.Web.API.dll"]