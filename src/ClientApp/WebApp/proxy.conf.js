const target = process.env.IAM_API_PROXY_TARGET;

if (!target) {
  throw new Error('IAM_API_PROXY_TARGET must be set when running the Angular development server.');
}

const proxyOptions = {
  target,
  changeOrigin: true,
  secure: false,
};

module.exports = {
  '/api/**': proxyOptions,
  '/.well-known/**': proxyOptions,
  '/connect/**': proxyOptions,
  '/Account/**': proxyOptions,
};
