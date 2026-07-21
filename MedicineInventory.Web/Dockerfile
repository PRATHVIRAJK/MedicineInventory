FROM node:22-alpine AS build
WORKDIR /src

COPY MedicineInventory.Web/package*.json ./
RUN npm ci

COPY MedicineInventory.Web/ ./
RUN npm run build

FROM nginx:1.27-alpine AS final
COPY --from=build /src/dist /usr/share/nginx/html
COPY MedicineInventory.Web/nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 8080
