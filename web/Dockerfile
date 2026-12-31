FROM node:24-alpine AS source
WORKDIR /source
COPY package.json package-lock.json ./
RUN npm ci
COPY . .

FROM source AS test
CMD ["npm", "test", "--", "--watch=false"]

FROM source AS build
RUN npm run build

FROM nginx:1.29-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /source/dist/web/browser /usr/share/nginx/html
