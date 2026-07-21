FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY MedicineInventory.Domain/*.csproj MedicineInventory.Domain/
COPY MedicineInventory.Application/*.csproj MedicineInventory.Application/
COPY MedicineInventory.Infrastructure/*.csproj MedicineInventory.Infrastructure/
COPY MedicineInventory/*.csproj MedicineInventory/
RUN dotnet restore MedicineInventory/MedicineInventory.csproj

COPY MedicineInventory.Domain/ MedicineInventory.Domain/
COPY MedicineInventory.Application/ MedicineInventory.Application/
COPY MedicineInventory.Infrastructure/ MedicineInventory.Infrastructure/
COPY MedicineInventory/ MedicineInventory/

RUN dotnet publish MedicineInventory/MedicineInventory.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "MedicineInventory.dll"]
