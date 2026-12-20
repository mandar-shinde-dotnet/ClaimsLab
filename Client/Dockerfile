# Stage 1: Build Angular
FROM node:24-alpine AS build

WORKDIR /app

COPY package.json package-lock.json ./

RUN npm ci

COPY . .

RUN npm run build -- --configuration production


# Stage 2: Serve static files
FROM nginx:alpine

COPY nginx.conf /etc/nginx/conf.d/default.conf

COPY --from=build \
    /app/dist/Client/browser/ \
    /usr/share/nginx/html/

EXPOSE 8080

CMD ["nginx", "-g", "daemon off;"]