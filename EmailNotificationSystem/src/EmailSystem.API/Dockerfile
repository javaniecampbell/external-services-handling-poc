FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["EmailSystem.API/EmailSystem.API.csproj", "EmailSystem.API/"]
COPY ["EmailSystem.Data/EmailSystem.Data.csproj", "EmailSystem.Data/"]
COPY ["SharedServices.Email/SharedServices.Email.csproj", "SharedServices.Email/"]
RUN dotnet restore "EmailSystem.API/EmailSystem.API.csproj"
COPY . .
WORKDIR "/src/EmailSystem.API"
RUN dotnet build "EmailSystem.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "EmailSystem.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "EmailSystem.API.dll"]
