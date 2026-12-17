<script setup lang="ts">
import { ref, computed } from 'vue';

interface Option {
  label: string;
  value: any;
  disabled?: boolean;
}

interface Props {
  modelValue?: any;
  options?: Option[];
  placeholder?: string;
  disabled?: boolean;
  clearable?: boolean;
  loading?: boolean;
}

const props = withDefaults(defineProps<Props>(), {
  options: () => [],
  placeholder: '请选择',
  disabled: false,
  clearable: false,
  loading: false,
});

const emit = defineEmits(['update:modelValue', 'change', 'clear']);

const isOpen = ref(false);

const selectedOption = computed(() => {
  if (!props.options || !Array.isArray(props.options)) return null;
  return props.options.find((opt) => opt && 'value' in opt && opt.value === props.modelValue);
});

const selectOption = (option: Option) => {
  if (!option || !('value' in option) || option.disabled || props.loading) return;
  emit('update:modelValue', option.value);
  emit('change', option.value);
  isOpen.value = false;
};

const clearSelection = (e: MouseEvent) => {
  e.stopPropagation();
  emit('update:modelValue', '');
  emit('clear');
};

const toggleDropdown = () => {
  if (props.disabled || props.loading) return;
  isOpen.value = !isOpen.value;
};

const closeDropdown = () => {
  isOpen.value = false;
};
</script>

<template>
  <div class="os-select" :class="{ 'is-open': isOpen, 'is-disabled': disabled, 'is-loading': loading }">
    <div class="os-select-trigger" @click="toggleDropdown">
      <span class="os-select-value" :class="{ 'is-placeholder': !selectedOption }">
        {{ loading ? '加载中...' : selectedOption && 'label' in selectedOption ? selectedOption.label : placeholder }}
      </span>
      <div class="os-select-actions">
        <button v-if="clearable && selectedOption && !loading" class="os-select-clear" @click="clearSelection">
          ×
        </button>
        <span class="os-select-arrow" :class="{ 'is-spinning': loading }">
          {{ loading ? '◌' : '▼' }}
        </span>
      </div>
    </div>
    <div v-if="isOpen" class="os-select-dropdown" @click="closeDropdown">
      <div class="os-select-options" @click.stop>
        <template
          v-for="(option, index) in Array.isArray(options) ? options : []"
          :key="option && 'value' in option ? option.value : `option-${index}`"
        >
          <div
            v-if="option && 'label' in option && 'value' in option"
            class="os-select-option"
            :class="{ 'is-selected': 'value' in option && option.value === modelValue, 'is-disabled': option.disabled }"
            @click="selectOption(option)"
          >
            {{ option.label }}
          </div>
        </template>
        <div v-if="!loading && (!Array.isArray(options) || !options.length)" class="os-select-empty">暂无数据</div>
        <div v-if="loading" class="os-select-loading">加载中...</div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.os-select {
  position: relative;
  min-width: 160px;
}

.os-select-trigger {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 10px 12px;
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border-light);
  border-radius: 8px;
  cursor: pointer;
  transition: all var(--os-transition-fast);
}

.os-select-trigger:hover {
  border-color: var(--os-accent-blue);
}

.os-select.is-open .os-select-trigger {
  border-color: var(--os-accent-blue);
  box-shadow: 0 0 0 3px rgba(26, 125, 255, 0.1);
}

.os-select.is-disabled .os-select-trigger {
  opacity: 0.5;
  cursor: not-allowed;
}

.os-select-value {
  color: var(--os-text-primary);
  font-size: var(--os-font-size-xs-plus);
  font-family: var(--os-font-sans);
}

.os-select-value.is-placeholder {
  color: var(--os-text-secondary);
}

.os-select-actions {
  display: flex;
  align-items: center;
  gap: 8px;
}

.os-select-clear {
  background: none;
  border: none;
  color: var(--os-text-secondary);
  cursor: pointer;
  font-size: var(--os-font-size-xs-plus);
  padding: 0;
  width: 20px;
  height: 20px;
  display: flex;
  align-items: center;
  justify-content: center;
  border-radius: 4px;
  transition: all var(--os-transition-fast);
}

.os-select-clear:hover {
  background: rgba(255, 255, 255, 0.1);
  color: var(--os-text-primary);
}

.os-select-arrow {
  color: var(--os-text-secondary);
  font-size: var(--os-font-size-xs-plus);
  transition: transform var(--os-transition-fast);
}

.os-select.is-open .os-select-arrow {
  transform: rotate(180deg);
}

.os-select-dropdown {
  position: absolute;
  z-index: 2000;
  top: 100%;
  left: 0;
  right: 0;
  margin-top: 4px;
}

.os-select-options {
  background: var(--os-glass-bg);
  backdrop-filter: blur(20px);
  border: 1px solid var(--os-glass-border-light);
  border-radius: 8px;
  max-height: 240px;
  overflow-y: auto;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.15);
}

.os-select-option {
  padding: 10px 12px;
  cursor: pointer;
  color: var(--os-text-secondary);
  font-size: var(--os-font-size-xs-plus);
  transition: all var(--os-transition-fast);
  font-family: var(--os-font-sans);
}

.os-select-option:hover {
  background: rgba(255, 255, 255, 0.1);
  color: var(--os-text-primary);
}

.os-select-option.is-selected {
  background: rgba(26, 125, 255, 0.1);
  color: var(--os-accent-blue);
}

.os-select-option.is-disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.os-select-empty,
.os-select-loading {
  padding: 20px;
  text-align: center;
  color: var(--os-text-secondary);
  font-size: var(--os-font-size-xs-plus);
}

.os-select-arrow.is-spinning {
  animation: spin 1s linear infinite;
}

@keyframes spin {
  from {
    transform: rotate(0deg);
  }
  to {
    transform: rotate(360deg);
  }
}
</style>
