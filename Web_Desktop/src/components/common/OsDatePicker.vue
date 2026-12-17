<script setup lang="ts">
import { ref, computed, watch } from 'vue';

interface Props {
  modelValue?: string;
  type?: 'date' | 'datetime' | 'time';
  placeholder?: string;
  disabled?: boolean;
}

const props = withDefaults(defineProps<Props>(), {
  type: 'date',
  placeholder: '请选择',
  disabled: false,
});

const emit = defineEmits(['update:modelValue', 'change']);

const inputType = computed(() => {
  if (props.type === 'datetime') return 'datetime-local';
  if (props.type === 'time') return 'time';
  return 'datetime-local';
});

const handleInputChange = (e: Event) => {
  const input = e.target as HTMLInputElement;
  emit('update:modelValue', input.value);
  emit('change', input.value);
};
</script>

<template>
  <div class="os-date-picker" :class="{ 'is-disabled': disabled }">
    <input
      :type="inputType"
      :value="modelValue"
      :placeholder="placeholder"
      :disabled="disabled"
      class="os-date-picker-input"
      @change="handleInputChange"
    />
  </div>
</template>

<style scoped>
.os-date-picker {
  position: relative;
  min-width: 200px;
}

.os-date-picker-input {
  width: 100%;
  padding: 10px 12px;
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border-light);
  border-radius: 8px;
  color: var(--os-text-primary);
  font-size: var(--os-font-size-xs-plus);
  outline: none;
  transition: all var(--os-transition-fast);
}

.os-date-picker-input:hover {
  border-color: var(--os-accent-blue);
}

.os-date-picker-input:focus {
  border-color: var(--os-accent-blue);
  box-shadow: 0 0 0 3px rgba(26, 125, 255, 0.1);
}

.os-date-picker-input:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}
</style>
