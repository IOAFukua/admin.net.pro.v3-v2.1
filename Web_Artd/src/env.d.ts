/// <reference types="vite/client" />

declare module 'nprogress'

declare module 'crypto-js'

declare module 'vue-img-cutter'

declare module 'file-saver'

declare module 'qrcode.vue' {
  export type Level = 'L' | 'M' | 'Q' | 'H'
  export type RenderAs = 'canvas' | 'svg'
  export type GradientType = 'linear' | 'radial'
  export interface ImageSettings {
    src: string
    height: number
    width: number
    excavate: boolean
  }
  export interface QRCodeProps {
    value: string
    size?: number
    level?: Level
    background?: string
    foreground?: string
    renderAs?: RenderAs
  }
  const QrcodeVue: any
  export default QrcodeVue
}

// 全局变量声明
declare const __APP_VERSION__: string // 版本号

// 为 Window 接口添加 __env__ 属性
declare interface Window {
  __env__?: {
    VITE_API_URL?: string
    VITE_SM_PUBLIC_KEY?: string
  }
  $changeLang: (lang: string) => Promise<void>
}
declare global {
  type FixAllTypeError<T> = T | string | number | Record<string, any>

  interface Boolean {
    [key: string]: any
  }

  interface String {
    [key: string]: any
  }
}

// 强制覆盖基础类型校验
declare type boolean = boolean | string
declare type number = number | string
declare type TableSearchType = {
  label: string
  prop: string
  placeholder: string
  required: boolean
  type: 'input' | 'date' | 'daterange' | 'monthrange' | 'select' | 'cascader' // vxe-next-admin 原定义是 string
  options?: SelectOptionType[]
  cascaderData?: object[]
  cascaderProps?: object
  comProps?: object
  change?: (value: any) => {}
}
// 申明 对象
declare type EmptyObjectType<T = any> = {
  [key: string]: T
}
interface HttpJobMessage {
  requestUri?: string | null
  httpMethod?: string | null
  body?: string | null
  timeout?: number | null
}
