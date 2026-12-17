import type { App } from 'vue'
import { createRouter, createWebHashHistory } from 'vue-router'
import { staticRoutes } from './routes/staticRoutes'
import { configureNProgress } from '@/utils/router'
import { setupBeforeEachGuard } from './guards/beforeEach'
import { setupAfterEachGuard } from './guards/afterEach'

// 创建路由实例
export const router = createRouter({
  history: createWebHashHistory(),
  routes: staticRoutes // 静态路由
})

// 初始化路由
export function initRouter(app: App<Element>): void {
  configureNProgress() // 顶部进度条
  // 注册静态路由中的iframe路由到IframeRouteManager
  import('./core/IframeRouteManager').then(({ IframeRouteManager }) => {
    const iframeManager = IframeRouteManager.getInstance()

    // 遍历静态路由，添加iframe路由
    const addIframeRoutes = (routes: any[]) => {
      routes.forEach((route) => {
        if (route.meta?.isIframe) {
          iframeManager.add(route)
        }
        if (route.children?.length) {
          addIframeRoutes(route.children)
        }
      })
    }

    addIframeRoutes(staticRoutes)
  })
  setupBeforeEachGuard(router) // 路由前置守卫
  setupAfterEachGuard(router) // 路由后置守卫
  app.use(router)
}

// 主页路径，默认使用菜单第一个有效路径，配置后使用此路径
export const HOME_PAGE_PATH = ''
