const { defineConfig } = require("cypress");

module.exports = defineConfig({
  allowCypressEnv: false,

  e2e: {
    baseUrl: 'https://localhost:7235', // Проверь порт своего проекта!
    experimentalStudio: true,          // Включаем ту самую "палочку"
    setupNodeEvents(on, config) {
      // implement node event listeners here
    },
  },
});
