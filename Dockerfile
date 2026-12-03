# 1. Build the React app
FROM node:20-alpine AS client
WORKDIR /client
COPY fitmanager-client/package*.json ./
RUN npm ci
COPY fitmanager-client/ ./
RUN npm run build

# 2. Build the API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY FitManager.API/FitManager.API.csproj FitManager.API/
RUN dotnet restore FitManager.API/FitManager.API.csproj
COPY FitManager.API/ FitManager.API/
RUN dotnet publish FitManager.API/FitManager.API.csproj -c Release -o /out --no-restore

# 3. The final image: only what is needed to run
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /out ./
COPY --from=client /client/dist ./wwwroot
RUN mkdir -p /data
ENV ConnectionStrings__Default="Data Source=/data/fitmanager.db"
EXPOSE 8080
ENTRYPOINT ["dotnet", "FitManager.API.dll"]