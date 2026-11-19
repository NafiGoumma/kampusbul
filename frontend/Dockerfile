# KampüsBul ön yüz – Vite derlemesi + nginx (statik dosyalar ve /api ters vekili)
# Derleme bağlamı: frontend/

FROM node:24-alpine AS derleme
WORKDIR /app
COPY package.json package-lock.json .npmrc ./
RUN npm ci --no-audit
COPY . .
RUN npm run build

FROM nginx:1.29-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=derleme /app/dist /usr/share/nginx/html
EXPOSE 80
