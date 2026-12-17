import { createApp } from 'vue';
import { createPinia } from 'pinia';
import ElementPlus from 'element-plus';
import 'element-plus/dist/index.css';
import VxeTable from 'vxe-table';
import 'vxe-table/lib/style.css';
import App from './App.vue';
import './styles/common.css';
import './styles/style.css';
import './styles/admin-app.css';
import './styles/vxe-table-dark.css';
import './styles/element-plus.css';

const app = createApp(App);

app.use(createPinia());
app.use(ElementPlus);

// VXE Table 全局配置 - 消除控制台警告
app.use(VxeTable, {
  table: {
    border: true,
    stripe: true,
    showOverflow: true,
    rowConfig: { isHover: true },
    columnConfig: { resizable: true },
  },
  pager: {
    perfect: true,
    pageSizes: [10, 20, 50, 100],
    layouts: ['PrevPage', 'Number', 'NextPage', 'FullJump', 'Total'],
  },
  tooltip: {
    trigger: 'hover',
  },
});

app.mount('#app');
