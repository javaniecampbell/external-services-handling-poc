FROM mcr.microsoft.com/azure-functions/dotnet-isolated:4-dotnet-isolated8.0 AS base
WORKDIR /home/site/wwwroot
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["EmailSystem.Functions/EmailSystem.Functions.csproj", "EmailSystem.Functions/"]
COPY ["EmailSystem.Data/EmailSystem.Data.csproj", "EmailSystem.Data/"]
COPY ["SharedServices.Email/SharedServices.Email.csproj", "SharedServices.Email/"]
RUN dotnet restore "EmailSystem.Functions/EmailSystem.Functions.csproj"
COPY . .
WORKDIR "/src/EmailSystem.Functions"
RUN dotnet build "EmailSystem.Functions.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "EmailSystem.Functions.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /home/site/wwwroot
COPY --from=publish /app/publish .
ENV AzureWebJobsScriptRoot=/home/site/wwwroot \
    AzureFunctionsJobHost__Logging__Console__IsEnabled=true

