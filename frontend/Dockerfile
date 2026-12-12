# The frontend image for docker compose. On Render (#47) the frontend is a Static Site and this file is not used.
FROM node:22-alpine AS build
WORKDIR /app

# Install before the code is copied, so that the layer with node_modules is reused until the lock file changes.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
# Vite writes VITE_API_URL into the bundle at build time. The address is public, so it is not a secret.
ARG VITE_API_URL
RUN : "${VITE_API_URL:?Set the build argument VITE_API_URL}" && npm run build

FROM nginxinc/nginx-unprivileged:1.30.6-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
