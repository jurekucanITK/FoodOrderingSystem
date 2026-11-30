FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

COPY FoodOrdering.CategoriesService.csproj .
RUN dotnet restore

COPY . .
RUN dotnet publish -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine
WORKDIR /app
COPY --from=build /app .

USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "FoodOrdering.CategoriesService.dll"]
