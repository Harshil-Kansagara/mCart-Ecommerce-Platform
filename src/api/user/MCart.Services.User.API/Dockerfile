FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["src/api/user/MCart.Services.User.API/MCart.Services.User.Web.API.csproj", "src/api/user/MCart.Services.User.API/"]
COPY ["src/api/user/MCart.Services.User.Data/MCart.Services.User.Data.csproj", "src/api/user/MCart.Services.User.Data/"]
COPY ["src/api/user/MCart.Services.User.DTOs/MCart.Services.User.DTOs.csproj", "src/api/user/MCart.Services.User.DTOs/"]
COPY ["src/api/user/MCart.Services.User.Services/MCart.Services.User.Services.csproj", "src/api/user/MCart.Services.User.Services/"]
COPY ["src/api/user/MCart.Services.User.Shared/MCart.Services.User.Shared.csproj", "src/api/user/MCart.Services.User.Shared/"]
COPY ["src/api/user/MCart.Services.User.Utils/MCart.Services.User.Utils.csproj", "src/api/user/MCart.Services.User.Utils/"]

RUN dotnet restore "./src/api/user/MCart.Services.User.API/MCart.Services.User.Web.API.csproj"


COPY . .
WORKDIR "/src/src/api/user/MCart.Services.User.API"

RUN dotnet build "./MCart.Services.User.Web.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./MCart.Services.User.Web.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
USER root
RUN apt-get update && \
	apt-get install -y libgssapi-krb5-2 && \
	rm -rf /var/lib/apt/lists/*
USER $APP_UID
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "MCart.Services.User.Web.API.dll"]