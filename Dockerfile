# ---------- 1) Compilar la interfaz (React) ----------
FROM node:22-alpine AS web
WORKDIR /src/web
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
# vite.config.ts compila hacia ../api/wwwroot
RUN npm run build

# ---------- 2) Publicar la API (.NET) con la interfaz dentro ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY api/ ./api/
COPY --from=web /src/api/wwwroot ./api/wwwroot
RUN dotnet publish api/ITSupportDesk.Api.csproj -c Release -o /app --no-self-contained

# ---------- 3) Imagen final ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=api /app ./

ENV ASPNETCORE_URLS=http://+:8080 \
    ConnectionStrings__Default="Data Source=/data/itsupportdesk.db"

# La base de datos SQLite vive en un volumen para sobrevivir a los reinicios
VOLUME /data
EXPOSE 8080

ENTRYPOINT ["dotnet", "ITSupportDesk.Api.dll"]
