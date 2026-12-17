import { createI18n } from 'vue-i18n';

// 导入语言包
import zhCN from './lang/zh-CN';
import en from './lang/en';

// 导入页面语言包
import zhCNPages from './pages/zh-CN';
import enPages from './pages/en';

// 导入菜单语言包
import zhCNMenu from './menu/zh-CN';
import enMenu from './menu/en';

// 语言包对象
const messages = {
  'zh-CN': {
    ...zhCN,
    ...zhCNPages,
    ...zhCNMenu,
  },
  en: {
    ...en,
    ...enPages,
    ...enMenu,
  },
};

// 获取默认语言
const getDefaultLanguage = () => {
  const savedLang = localStorage.getItem('language');
  if (savedLang && Object.keys(messages).includes(savedLang)) {
    return savedLang;
  }

  const navigatorLang = navigator.language || navigator.userLanguage;
  for (const lang of Object.keys(messages)) {
    if (navigatorLang.includes(lang)) {
      return lang;
    }
  }

  return 'zh-CN';
};

// 创建 i18n 实例
const i18n = createI18n({
  legacy: false,
  locale: getDefaultLanguage(),
  fallbackLocale: 'zh-CN',
  messages,
});

export default i18n;
export { messages };
