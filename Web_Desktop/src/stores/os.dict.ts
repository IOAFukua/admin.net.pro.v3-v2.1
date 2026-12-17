import { defineStore } from 'pinia';
import { getAPI } from '/@/utils/axios-utils';
import { SysDictTypeApi } from '/@/api-services/_system/api';

interface DictDataItem {
  label: string;
  value: string | number;
  code?: string;
  tagType?: string;
  orderNo?: number;
  [key: string]: any;
}

interface DictData {
  [key: string]: DictDataItem[];
}

export const useOsDictStore = defineStore('os.dict', {
  state: (): { dictList: DictData } => ({
    dictList: {},
  }),

  actions: {
    async setDictList() {
      const dictList = await getAPI(SysDictTypeApi)
        .apiSysDictTypeAllDictListGet()
        .then((res) => res.data.result ?? {});

      const dictListTemp: DictData = JSON.parse(JSON.stringify(dictList));
      Object.keys(dictList).forEach((key) => {
        dictListTemp[key].forEach((item: DictDataItem) => {
          if (item.value !== undefined && item.value !== null) {
            item.value = isNaN(Number(item.value)) ? item.value : Number(item.value);
          }
        });
        dictListTemp[key].sort((a: DictDataItem, b: DictDataItem) => (a.orderNo ?? 0) - (b.orderNo ?? 0));
      });

      this.dictList = dictListTemp;
      return this.dictList;
    },

    getDictDataByTypeCode(typeCode: string): DictDataItem[] {
      const upperTypeCode = typeCode.charAt(0).toUpperCase() + typeCode.slice(1);
      return this.dictList[upperTypeCode] || [];
    },

    getDictItemByValue(typeCode: string, value: number | string): DictDataItem | undefined {
      if (value === null || value === undefined) return undefined;
      const data = this.getDictDataByTypeCode(typeCode);
      const _value = String(value);
      return data.find((item) => String(item.value) === _value);
    },

    getDictLabel(typeCode: string, value: number | string): string {
      const item = this.getDictItemByValue(typeCode, value);
      return item?.label ?? String(value);
    },

    getDictOptions(typeCode: string, includeAll = false): { label: string; value: string | number }[] {
      const data = this.getDictDataByTypeCode(typeCode);
      const options = data.map((item) => ({
        label: item.label,
        value: item.value,
      }));
      if (includeAll) {
        return [{ label: '全部', value: undefined as any }, ...options];
      }
      return options;
    },
  },
});
