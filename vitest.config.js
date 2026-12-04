export default {
  test: {
    include: ['tests/js/**/*.test.js'],
    coverage: {
      // Tout le JavaScript écrit à la main, même celui qu'aucun test ne chargerait.
      include: ['public/*.js', 'easteregg/casino/Casino.Server/wwwroot/*.js', 'easteregg/casino/Casino.Server/Components/**/*.js', 'vitest.config.js'],
    },
  },
};
