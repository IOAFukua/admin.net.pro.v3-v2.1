import { ref, reactive, watch } from 'vue';
import type { FormFieldConfig, DetailTableConfig, UseFormOptions } from '/@/types';

export function useForm(options: UseFormOptions) {
  const formData = reactive<any>({});
  const errors = reactive<Record<string, string>>({});
  const loading = ref(false);

  const detailTableData = reactive<Record<string, DetailTableData>>({});

  const initDetailTables = () => {
    const { detailTables = [] } = options;
    detailTables.forEach((table) => {
      if (table?.key) {
        detailTableData[table.key] = {
          items: [],
          currentItem: {},
          editingIndex: -1,
          dialogVisible: false,
          errors: {},
        };
      }
    });
  };

  const initFormData = (initialData?: any) => {
    const { fields = [], detailTables = [] } = options;
    const dataToUse = initialData !== undefined ? initialData : options.initialData || {};

    fields.forEach((field) => {
      if (!field?.key) return;
      if (dataToUse && dataToUse[field.key] !== undefined) {
        formData[field.key] = dataToUse[field.key];
      } else {
        if (field.type === 'select' && field.options?.[0]) {
          formData[field.key] = field.options[0].value;
        } else if (field.type === 'number') {
          formData[field.key] = 0;
        } else {
          formData[field.key] = '';
        }
      }
    });

    detailTables.forEach((table) => {
      if (table?.key && detailTableData[table.key]) {
        if (dataToUse && dataToUse[table.key] && Array.isArray(dataToUse[table.key])) {
          detailTableData[table.key].items = [...dataToUse[table.key]];
        } else {
          detailTableData[table.key].items = [];
        }
      }
    });
  };

  const validate = (): boolean => {
    const { fields = [] } = options;
    let isValid = true;
    Object.keys(errors).forEach((key) => delete errors[key]);

    fields.forEach((field) => {
      if (field.required && !formData[field.key]) {
        errors[field.key] = `${field.label}不能为空`;
        isValid = false;
      }
    });

    return isValid;
  };

  const validateDetailItem = (tableKey: string): boolean => {
    const { detailTables = [] } = options;
    const tableData = detailTableData[tableKey];
    if (!tableData) return true;

    const table = detailTables.find((t) => t.key === tableKey);
    if (!table) return true;

    let isValid = true;
    Object.keys(tableData.errors).forEach((key) => delete tableData.errors[key]);

    table.formFields.forEach((field) => {
      if (field.required && !tableData.currentItem[field.key]) {
        tableData.errors[field.key] = `${field.label}不能为空`;
        isValid = false;
      }
    });

    return isValid;
  };

  const handleSubmit = async () => {
    const { detailTables = [], onSubmit } = options;
    if (!validate()) {
      return false;
    }

    loading.value = true;
    try {
      const submitData: any = { ...formData };
      detailTables.forEach((table) => {
        submitData[table.key] = detailTableData[table.key]?.items || [];
      });

      if (onSubmit) {
        await onSubmit(submitData);
      }
      return true;
    } catch (error) {
      console.error('表单提交失败:', error);
      return false;
    } finally {
      loading.value = false;
    }
  };

  const reset = () => {
    initFormData();
    Object.keys(errors).forEach((key) => delete errors[key]);
  };

  const setFieldValue = (key: string, value: any) => {
    formData[key] = value;
  };

  const getFieldValue = (key: string) => {
    return formData[key];
  };

  const initDetailItem = (tableKey: string) => {
    const { detailTables = [] } = options;
    const table = detailTables.find((t) => t.key === tableKey);
    if (!table) return {};

    const item: any = {};
    table.formFields.forEach((field) => {
      if (field.type === 'select' && field.options?.[0]) {
        item[field.key] = field.options[0].value;
      } else if (field.type === 'number') {
        item[field.key] = 0;
      } else {
        item[field.key] = '';
      }
    });
    return item;
  };

  const addDetailItem = (tableKey: string) => {
    const tableData = detailTableData[tableKey];
    if (!tableData) return;

    tableData.currentItem = initDetailItem(tableKey);
    tableData.editingIndex = -1;
    tableData.dialogVisible = true;
    Object.keys(tableData.errors).forEach((key) => delete tableData.errors[key]);
  };

  const editDetailItem = (tableKey: string, index: number) => {
    const tableData = detailTableData[tableKey];
    if (!tableData) return;

    tableData.currentItem = { ...tableData.items[index] };
    tableData.editingIndex = index;
    tableData.dialogVisible = true;
    Object.keys(tableData.errors).forEach((key) => delete tableData.errors[key]);
  };

  const deleteDetailItem = (tableKey: string, index: number) => {
    const tableData = detailTableData[tableKey];
    if (!tableData) return;

    tableData.items.splice(index, 1);
  };

  const saveDetailItem = (tableKey: string) => {
    const tableData = detailTableData[tableKey];
    if (!tableData) return;

    if (!validateDetailItem(tableKey)) {
      return false;
    }

    if (tableData.editingIndex >= 0) {
      tableData.items[tableData.editingIndex] = { ...tableData.currentItem };
    } else {
      tableData.items.push({ ...tableData.currentItem });
    }

    tableData.dialogVisible = false;
    return true;
  };

  const setDetailFieldValue = (tableKey: string, key: string, value: any) => {
    const tableData = detailTableData[tableKey];
    if (tableData) {
      tableData.currentItem[key] = value;
    }
  };

  watch(
    () => options.initialData,
    (newVal) => {
      if (newVal && typeof newVal === 'object') {
        const { fields = [], detailTables = [] } = options;
        Object.keys(newVal).forEach((key) => {
          if (fields.find((f) => f?.key === key)) {
            formData[key] = newVal[key];
          }
          const table = detailTables.find((t) => t?.key === key);
          if (table && detailTableData[key] && Array.isArray(newVal[key])) {
            detailTableData[key].items = [...newVal[key]];
          }
        });
      }
    },
    { deep: true }
  );

  initDetailTables();

  initFormData();

  return {
    formData,
    errors,
    loading,
    detailTableData,
    validate,
    validateDetailItem,
    handleSubmit,
    reset,
    setFieldValue,
    getFieldValue,
    initFormData,
    addDetailItem,
    editDetailItem,
    deleteDetailItem,
    saveDetailItem,
    setDetailFieldValue,
  };
}
