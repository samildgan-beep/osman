FROM node:24-slim
WORKDIR /app
COPY . .
ENV NODE_ENV=production HOST=0.0.0.0 PORT=3000 TRUST_PROXY=1 DATA_DIR=/veri
VOLUME /veri
EXPOSE 3000
CMD ["node", "server.js"]