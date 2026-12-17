import { defineConfig, loadEnv, type ConfigEnv } from 'vite'
import vue from '@vitejs/plugin-vue'
import path from 'path'
import { fileURLToPath } from 'url'
// import vueDevTools from 'vite-plugin-vue-devtools'
import viteCompression from 'vite-plugin-compression'
import Components from 'unplugin-vue-components/vite'
import AutoImport from 'unplugin-auto-import/vite'
import ElementPlus from 'unplugin-element-plus/vite'
import { ElementPlusResolver } from 'unplugin-vue-components/resolvers'
import tailwindcss from '@tailwindcss/vite'
import fs from 'fs'
import { webUpdateNotice } from '@plugin-web-update-notification/vite'
import vitePluginsAutoI18n, { EmptyTranslator } from 'vite-auto-i18n-plugin'
// import { visualizer } from 'rollup-plugin-visualizer'

export default defineConfig((mode: ConfigEnv) => {
  const env = loadEnv(mode.mode, process.cwd())
  fs.writeFileSync('./public/config.js', `window.__env__ = ${JSON.stringify(env, null, 2)} `)

  return {
    define: {
      __APP_VERSION__: JSON.stringify(env.VITE_VERSION),
      __VUE_I18N_LEGACY_API__: JSON.stringify(false),
      __VUE_I18N_FULL_INSTALL__: JSON.stringify(false),
      __INTLIFY_PROD_DEVTOOLS__: JSON.stringify(false),
      __NEXT_VERSION__: JSON.stringify(process.env.npm_package_version),
      __NEXT_NAME__: JSON.stringify(process.env.npm_package_name)
    },
    // base: env.VITE_BASE_URL || './',
    base: mode.command === 'serve' ? './' : env.VITE_BASE_URL,
    server: {
      port: Number(env.VITE_PORT),
      proxy: {
        '^/api': {
          target: env.VITE_API_URL,
          changeOrigin: true
        },
        '^/[Uu]pload': {
          target: env.VITE_API_URL,
          changeOrigin: true
        },
        '^/[Ss]se': {
          target: env.VITE_API_URL,
          changeOrigin: true
        }
      },
      host: true
    },
    // 路径别名
    resolve: {
      alias: {
        '@': fileURLToPath(new URL('./src', import.meta.url)),
        '@views': resolvePath('src/views'),
        '@imgs': resolvePath('src/assets/images'),
        '@icons': resolvePath('src/assets/icons'),
        '@utils': resolvePath('src/utils'),
        '@store': resolvePath('src/store'),
        '@styles': resolvePath('src/assets/styles'),
        vue: 'vue/dist/vue.esm-bundler.js'
      }
    },
    build: {
      target: 'es2015',
      outDir: 'dist',
      chunkSizeWarningLimit: 2000,
      minify: 'terser',
      terserOptions: {
        compress: {
          // 生产环境去除 console
          drop_console: true,
          // 生产环境去除 debugger
          drop_debugger: true
        }
      },
      dynamicImportVarsOptions: {
        warnOnError: true,
        exclude: [],
        include: ['src/views/**/*.vue']
      }
    },
    plugins: [
      vue(),
      tailwindcss(),
      // 自动按需导入 API
      AutoImport({
        imports: ['vue', 'vue-router', 'pinia', '@vueuse/core'],
        dts: 'src/types/import/auto-imports.d.ts',
        resolvers: [ElementPlusResolver()],
        eslintrc: {
          enabled: true,
          filepath: './.auto-import.json',
          globalsPropValue: true
        }
      }),
      // 自动按需导入组件
      Components({
        dts: 'src/types/import/components.d.ts',
        resolvers: [ElementPlusResolver()]
      }),
      // 按需定制主题配置
      ElementPlus({
        useSource: true
      }),
      // 压缩
      viteCompression({
        verbose: false, // 是否在控制台输出压缩结果
        disable: false, // 是否禁用
        algorithm: 'gzip', // 压缩算法
        ext: '.gz', // 压缩后的文件名后缀
        threshold: 10240, // 只有大小大于该值的资源会被处理 10240B = 10KB
        deleteOriginFile: false // 压缩后是否删除原文件
      }),
      vitePluginsAutoI18n({
        // 是否触发翻译
        enabled: true,
        // 源语言
        originLang: 'zh-cn',
        // 目标语言列表
        targetLangList: ['en'], // 'zh-hk', 'zh-tw',
        // 翻译文件配置生成路径
        globalPath: './lang',
        // 指定只翻译某些目录路径（白名单），默认为src
        includePath: [/src\/views\//, /src\/components\/selector\//],
        // 翻译调用函数名称，例如$t 表示翻译调用时的函数名
        translateKey: '$tr',
        // 是否清除已经不在上下文中的内容（清除项目中不再使用到的源语言键值对）
        isClear: true,
        // 翻译器
        translator: new EmptyTranslator()
        // 火山引擎AI翻译器 https://www.volcengine.com/docs/82379/1330310
        // translator: new VolcengineTranslator({
        // 	apiKey: '',
        // 	model: 'deepseek-r1-250528',
        // }),
        // translator: new YoudaoTranslator({
        // 	appId: '',
        // 	appKey: '',
        // }),
        // translator: new GoogleTranslator({
        // 	proxyOption: {
        // 		host: '127.0.0.1',
        // 		port: 7890,
        // 		headers: {
        // 			'User-Agent': 'Node',
        // 		},
        // 	},
        // }),
      }),
      webUpdateNotice({
        versionType: 'build_timestamp',
        notificationConfig: {
          placement: 'topLeft'
        },
        notificationProps: {
          title: '📢 系统更新',
          description: '系统更新啦，请刷新页面！',
          buttonText: '刷新',
          dismissButtonText: '忽略'
        }
      })
      // Cesium 静态资源复制

      // vueDevTools() - 已禁用，避免与浏览器扩展冲突
      // 打包分析
      // visualizer({
      //   open: true,
      //   gzipSize: true,
      //   brotliSize: true,
      //   filename: 'dist/stats.html' // 分析图生成的文件名及路径
      // })
    ],
    // 依赖预构建：避免运行时重复请求与转换，提升首次加载速度
    optimizeDeps: {
      include: [
        'echarts/core',
        'echarts/charts',
        'echarts/components',
        'echarts/renderers',
        'xlsx',
        'xgplayer',
        'crypto-js',
        'file-saver',
        'vue-img-cutter',
        'element-plus/es',
        'element-plus/es/components/*/style/css',
        'element-plus/es/components/message-box/style/index',
        'element-plus/es/components/notification/style/index',
        'element-plus/es/components/message/style/index',
        'element-plus/es/components/upload/style/index',
        'element-plus/es/components/button/style/index',
        'element-plus/es/components/icon/style/index'
      ]
    },
    css: {
      preprocessorOptions: {
        // sass variable and mixin
        scss: {
          additionalData: `
            @use "@styles/core/el-light.scss" as *; 
            @use "@styles/core/mixin.scss" as *;
          `
        }
      },
      postcss: {
        plugins: [
          {
            postcssPlugin: 'internal:charset-removal',
            AtRule: {
              charset: (atRule) => {
                if (atRule.name === 'charset') {
                  atRule.remove()
                }
              }
            }
          }
        ]
      }
    }
  }
})

function resolvePath(paths: string) {
  return path.resolve(__dirname, paths)
}
