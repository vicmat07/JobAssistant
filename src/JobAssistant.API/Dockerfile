FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
USER $APP_UID
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Directory.Packages.props", "./"]
COPY ["src/JobAssistant.API/JobAssistant.API.csproj", "src/JobAssistant.API/"]
COPY ["src/JobAssistant.Application/JobAssistant.Application.csproj", "src/JobAssistant.Application/"]
COPY ["src/JobAssistant.Domain/JobAssistant.Domain.csproj", "src/JobAssistant.Domain/"]
COPY ["src/JobAssistant.Infrastructure/JobAssistant.Infrastructure.csproj", "src/JobAssistant.Infrastructure/"]
RUN dotnet restore "src/JobAssistant.API/JobAssistant.API.csproj"
COPY . .
WORKDIR "/src/src/JobAssistant.API"
RUN dotnet build "./JobAssistant.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./JobAssistant.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "JobAssistant.API.dll"]
