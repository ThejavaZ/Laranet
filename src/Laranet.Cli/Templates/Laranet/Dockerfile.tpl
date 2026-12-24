FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
# Compiles /css/app.css with the pinned Tailwind v4 standalone CLI, so the image
# never depends on CSS compiled on the host.
RUN dotnet publish "{{ProjectName}}.csproj" --configuration Release --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /app/Storage/uploads /app/Storage/logs
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "{{ProjectName}}.dll"]
