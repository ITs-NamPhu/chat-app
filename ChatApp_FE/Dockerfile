# Build stage
FROM node:22-alpine AS build
WORKDIR /app

COPY Chat-app/package.json Chat-app/package-lock.json ./
RUN npm ci

COPY Chat-app/ ./
ARG VITE_API_URL
ENV VITE_API_URL=$VITE_API_URL
RUN npm run build

# Runtime stage: serve SPA via nginx (nginx.conf here = ChatApp_FE/nginx.conf when context is ./ChatApp_FE)
FROM nginx:1.27-alpine AS final
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 80
