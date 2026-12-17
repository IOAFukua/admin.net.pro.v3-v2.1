import { defineConfig } from 'vite';
import vue from '@vitejs/plugin-vue';
import { resolve } from 'path';
var pathResolve = function (dir) {
  return resolve(__dirname, '.', dir);
};
export default defineConfig({
  plugins: [vue()],
  resolve: {
    alias: {
      '/@': pathResolve('./src/'),
    },
  },
  server: {
    port: 3000,
    host: true,
  },
  build: {
    target: 'es2015',
    minify: 'terser',
    terserOptions: {
      compress: {
        drop_console: true,
        drop_debugger: true,
      },
    },
    rollupOptions: {
      output: {
        manualChunks: {
          vendor: ['vue', 'pinia', 'vue-router'],
          element: ['element-plus'],
          vxe: ['vxe-table', 'xe-utils'],
        },
      },
    },
  },
});
