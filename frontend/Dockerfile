FROM node:24.16.0-bookworm-slim AS build
WORKDIR /src

COPY package.json package-lock.json ./
RUN npm ci --no-audit --no-fund

COPY angular.json tsconfig.json tsconfig.app.json ./
COPY public/ public/
COPY src/ src/
RUN npm run build -- --configuration production

FROM caddy:2.11.9-alpine AS runtime

RUN setcap -r /usr/bin/caddy \
    && addgroup -S caddy \
    && adduser -S -G caddy caddy \
    && mkdir -p /data/caddy /config/caddy \
    && chown -R caddy:caddy /data /config

COPY Caddyfile /etc/caddy/Caddyfile
COPY --from=build /src/dist/digitalhub-frontend/browser/ /srv/
USER caddy
EXPOSE 8443
