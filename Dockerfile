# 1. Используем SDK для сборки проекта
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Копируем файл проекта и восстанавливаем зависимости
COPY ["FaceApp2.csproj", "./"]
RUN dotnet restore "./FaceApp2.csproj"

# Копируем всё остальное и собираем
COPY . .
RUN dotnet build "FaceApp2.csproj" -c Release -o /app/build

# Публикуем приложение (подготовка к запуску)
FROM build AS publish
RUN dotnet publish "FaceApp2.csproj" -c Release -o /app/publish

# 2. Финальный образ (только рантайм, без лишнего мусора)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FaceApp2.dll"]