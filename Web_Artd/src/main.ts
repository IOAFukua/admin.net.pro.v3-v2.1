import '../lang/index.js';
import App from './App.vue'
import { createApp } from 'vue'
import { initStore } from './store'                 // Store
import { initRouter } from './router'               // Router
import language from './locales'                    // 国际化
import '@styles/core/tailwind.css'                  // tailwind
import '@styles/index.scss'       
import { directive } from './directives'
import { setupErrorHandle } from './utils/sys/error-handle'
import ElementPlus from 'element-plus';
import 'element-plus/dist/index.css'  //引入element-plus样式
// Vxe-Table
import { setupVXETable } from '@/hooks/setupVXETableHook';
// 全局组件
import { setupGlobComponents } from './components/globalComponents'
// 自定义字典组件
import sysDict from '@/components/sysDict/sysDict.vue';
// 组织架构图
import vue3TreeOrg from 'vue3-tree-org';
import 'vue3-tree-org/lib/vue3-tree-org.css';
// 电子签名
import VueSignaturePad from 'vue-signature-pad';
import other from '@/utils/other';
// 导入字体图标
import '@/assets/iconfont/font_2298093_rnp72ifj3ba.scss';
import '@/assets/font-awesome/font-awesome.scss';
// 离线图标加载
import "@utils/ui/iconify-loader";
import * as ElementPlusIconsVue from '@element-plus/icons-vue'
//引入VForm3库
import VForm3 from 'vform3-builds'
import 'vform3-builds/dist/designer.style.css'  //引入VForm3样式
// 关闭自动打印
import { disAutoConnect } from 'vue-plugin-hiprint';
disAutoConnect();

document.addEventListener(
  'touchstart',
  function () {},
  { passive: false }
)

// 全局捕获 ResizeObserver loop 错误
if (typeof ResizeObserver !== 'undefined') {
  // 保存原始的 ResizeObserver
  const OriginalResizeObserver = ResizeObserver;
  
  // 重写 ResizeObserver
  window.ResizeObserver = class extends OriginalResizeObserver {
    constructor(callback: ResizeObserverCallback) {
      // 创建一个防抖的回调函数
      let debounceTimer: number | null = null;
      
      const debouncedCallback = (entries: ResizeObserverEntry[], observer: ResizeObserver) => {
        if (debounceTimer) {
          clearTimeout(debounceTimer);
        }
        
        debounceTimer = window.setTimeout(() => {
          try {
            callback(entries, observer);
          } catch (error) {
            // 捕获所有错误，避免应用崩溃
            console.warn('ResizeObserver error caught:', error);
          }
        }, 100);
      };
      
      super(debouncedCallback);
    }
  };
}

const app = createApp(App)
for (const [key, component] of Object.entries(ElementPlusIconsVue)) {
  app.component(key, component)
}
initStore(app)
initRouter(app)
directive(app)
other.elSvg(app);


setupErrorHandle(app)
setupGlobComponents(app)

// 注册全局字典组件
app.component('GSysDict', sysDict);
app.use(ElementPlus);
app.use(setupVXETable)
app.use(language)
app.use(vue3TreeOrg);
app.use(VueSignaturePad);
app.use(VForm3)
app.mount('#app')

