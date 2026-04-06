from node:22-alpine as BUILD
WORKDIR /app

COPY src/web/storefront/package*.json ./
RUN npm install

COPY src/web/storefront/ .
RUN npm run build -- --configuration=production

FROM nginx:alpine AS final

RUN rm -rf /usr/share/nginx/html/*

COPY --from=build /app/dist/shop-app/browser /usr/share/nginx/html

COPY src/web/storefront/nginx/nginx.conf /etc/nginx/conf.d/default.conf
COPY src/web/storefront/nginx/mime.types /etc/nginx/mime.types

EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]