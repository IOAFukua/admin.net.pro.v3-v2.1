<template>
  <div class="search-box">
    <input
      v-model="localValue"
      type="text"
      :placeholder="placeholder"
      class="search-input"
      @keyup.enter="handleSearch"
    />
    <button @click="handleSearch" class="search-button">{{ searchText }}</button>
  </div>
</template>

<script setup lang="ts">
import { defineProps, defineEmits, ref, watch } from 'vue';

const props = defineProps<{
  modelValue: string;
  placeholder?: string;
  searchText?: string;
}>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: string): void;
  (e: 'search'): void;
}>();

const localValue = ref(props.modelValue);

watch(localValue, (newValue) => {
  emit('update:modelValue', newValue);
});

watch(
  () => props.modelValue,
  (newValue) => {
    localValue.value = newValue;
  }
);

const handleSearch = () => {
  emit('search');
};
</script>

<style scoped>
@import '/@/styles/search.css';
</style>
