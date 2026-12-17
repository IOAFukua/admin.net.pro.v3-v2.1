<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted, watch } from 'vue';
import { WidgetConfig, WidgetType, WeatherDataConfig } from '/@/types/widgets';
import WidgetBase from './WidgetBase.vue';

const props = defineProps<{
  widget: WidgetConfig;
}>();

const emit = defineEmits<{
  (e: 'update', updates: Partial<WidgetConfig>): void;
  (e: 'remove'): void;
  (e: 'bring-to-front'): void;
  (e: 'configure'): void;
}>();

const defaultWeatherData: WeatherDataConfig = {
  location: '北京',
  temperature: 22,
  condition: '晴朗',
  humidity: 45,
  windSpeed: 12,
  forecast: [
    { day: '今天', temp: 22, icon: '☀️' },
    { day: '明天', temp: 24, icon: '⛅' },
    { day: '后天', temp: 20, icon: '🌧️' },
    { day: '周四', temp: 18, icon: '🌥️' },
  ],
};

const apiWeatherData = ref<WeatherDataConfig | null>(null);
const isLoading = ref(false);

const getDataConfig = (): any => {
  if (!props.widget.config?.dataConfig) return null;
  try {
    return JSON.parse(props.widget.config.dataConfig);
  } catch {
    return null;
  }
};

const getNestedValue = (obj: any, path: string): any => {
  if (!obj || !path) return obj;
  return path.split('.').reduce((current, key) => current?.[key], obj);
};

const loadApiData = async () => {
  if (props.widget.config?.dataSource !== 'api' || !props.widget.config?.apiUrl) {
    apiWeatherData.value = null;
    return;
  }

  isLoading.value = true;
  try {
    const headers: Record<string, string> = {};
    if (props.widget.config?.apiHeaders) {
      try {
        Object.assign(headers, JSON.parse(props.widget.config.apiHeaders));
      } catch {
        console.error('Invalid API headers JSON');
      }
    }

    const options: RequestInit = {
      method: props.widget.config?.apiMethod || 'GET',
      headers: {
        'Content-Type': 'application/json',
        ...headers,
      },
    };

    if (props.widget.config?.apiMethod === 'POST' && props.widget.config?.apiParams) {
      try {
        options.body = props.widget.config.apiParams;
      } catch {
        console.error('Invalid API params JSON');
      }
    }

    const response = await fetch(props.widget.config?.apiUrl || '', options);
    if (response.ok) {
      const result = await response.json();
      const config = getDataConfig();

      if (config) {
        apiWeatherData.value = {
          location: props.widget.config?.location || '北京',
          temperature: getNestedValue(result, config.tempField) ?? result.temperature ?? 22,
          condition: getNestedValue(result, config.conditionField) ?? result.condition ?? '未知',
          humidity: getNestedValue(result, config.humidityField) ?? result.humidity ?? 50,
          windSpeed: getNestedValue(result, config.windField) ?? result.windSpeed ?? 0,
          forecast: result.forecast || [],
        };
      } else {
        apiWeatherData.value = {
          location: props.widget.config?.location || '北京',
          temperature: result.temperature ?? 22,
          condition: result.condition ?? '未知',
          humidity: result.humidity ?? 50,
          windSpeed: result.windSpeed ?? 0,
          forecast: result.forecast || [],
        };
      }
    }
  } catch (error) {
    console.error('Failed to fetch API data:', error);
    apiWeatherData.value = null;
  } finally {
    isLoading.value = false;
  }
};

const weatherData = computed((): WeatherDataConfig => {
  if (apiWeatherData.value) {
    return apiWeatherData.value;
  }

  const config = getDataConfig();
  if (config && config.temperature !== undefined) {
    return {
      location: props.widget.config?.location || '北京',
      temperature: config.temperature,
      condition: config.condition || '未知',
      humidity: config.humidity || 50,
      windSpeed: config.windSpeed || 0,
      forecast: config.forecast || [
        { day: '今天', temp: config.temperature, icon: '☀️' },
        { day: '明天', temp: config.temperature + 2, icon: '⛅' },
      ],
    };
  }

  if (props.widget.config?.weatherData) {
    return props.widget.config.weatherData;
  }

  return defaultWeatherData;
});

const location = computed(() => {
  return props.widget.config?.location || weatherData.value.location || '北京';
});

const showForecast = computed(() => {
  return props.widget.config?.showForecast !== false;
});

let refreshInterval: number | null = null;

const refreshData = () => {
  const updates: Partial<WidgetConfig> = {
    config: {
      ...props.widget.config,
      weatherData: {
        ...weatherData.value,
        temperature: weatherData.value.temperature + Math.floor(Math.random() * 3 - 1),
        humidity: Math.max(0, Math.min(100, weatherData.value.humidity + Math.floor(Math.random() * 5 - 2))),
        windSpeed: Math.max(0, weatherData.value.windSpeed + Math.floor(Math.random() * 3 - 1)),
        forecast: weatherData.value.forecast.map((f) => ({
          ...f,
          temp: f.temp + Math.floor(Math.random() * 3 - 1),
        })),
      },
    },
  };
  emit('update', updates);
};

const loadData = () => {
  if (props.widget.config?.dataSource === 'api') {
    loadApiData();
  } else {
    apiWeatherData.value = null;
  }
};

onMounted(() => {
  loadData();
  if (props.widget.config?.refreshInterval) {
    refreshInterval = window.setInterval(refreshData, props.widget.config?.refreshInterval);
  }
});

onUnmounted(() => {
  if (refreshInterval) {
    clearInterval(refreshInterval);
    refreshInterval = null;
  }
});

watch(
  () => props.widget.dataConfig,
  () => {
    loadData();
  }
);

watch(
  () => props.widget.dataSource,
  () => {
    loadData();
  }
);

watch(
  () => props.widget.config?.refreshInterval,
  (newInterval) => {
    if (refreshInterval) {
      clearInterval(refreshInterval);
      refreshInterval = null;
    }
    if (newInterval) {
      refreshInterval = window.setInterval(refreshData, newInterval);
    }
  }
);
</script>

<template>
  <WidgetBase
    :widget="widget"
    @update="emit('update', $event)"
    @remove="emit('remove')"
    @bring-to-front="emit('bring-to-front')"
    @configure="emit('configure')"
  >
    <div class="weather-container">
      <div class="weather-header">
        <div class="location">{{ location }}</div>
        <div class="temperature">{{ weatherData.temperature }}°C</div>
        <div class="condition">{{ weatherData.condition }}</div>
      </div>
      <div class="weather-details">
        <div class="detail-item">
          <span class="detail-label">湿度</span>
          <span class="detail-value">{{ weatherData.humidity }}%</span>
        </div>
        <div class="detail-item">
          <span class="detail-label">风速</span>
          <span class="detail-value">{{ weatherData.windSpeed }} km/h</span>
        </div>
      </div>
      <div v-if="showForecast" class="weather-forecast">
        <div class="forecast-item" v-for="(day, index) in weatherData.forecast" :key="index">
          <div class="forecast-day">{{ day.day }}</div>
          <div class="forecast-icon">{{ day.icon }}</div>
          <div class="forecast-temp">{{ day.temp }}°</div>
        </div>
      </div>
    </div>
  </WidgetBase>
</template>

<style scoped>
.weather-container {
  width: 100%;
  height: 100%;
  display: flex;
  flex-direction: column;
  padding: 8px;
}

.weather-header {
  text-align: center;
  margin-bottom: 16px;
  animation: fadeIn 1s ease forwards;
}

.location {
  font-size: 12px;
  font-weight: 600;
  color: rgba(255, 255, 255, 0.9);
  margin-bottom: 2px;
}

.temperature {
  font-size: 20px;
  font-weight: 700;
  color: rgba(255, 255, 255, 1);
  margin-bottom: 2px;
}

.condition {
  font-size: 10px;
  color: rgba(255, 255, 255, 0.7);
}

.weather-details {
  display: flex;
  justify-content: space-around;
  margin-bottom: 8px;
  padding: 4px 0;
  border-top: 1px solid rgba(255, 255, 255, 0.1);
  border-bottom: 1px solid rgba(255, 255, 255, 0.1);
  animation: fadeIn 1s ease forwards;
  animation-delay: 0.2s;
  opacity: 0;
}

.detail-item {
  display: flex;
  flex-direction: column;
  align-items: center;
}

.detail-label {
  font-size: 10px;
  color: rgba(255, 255, 255, 0.6);
  margin-bottom: 1px;
}

.detail-value {
  font-size: 12px;
  font-weight: 500;
  color: rgba(255, 255, 255, 0.9);
}

.weather-forecast {
  flex: 1;
  display: flex;
  justify-content: space-between;
  align-items: center;
  animation: fadeIn 1s ease forwards;
  animation-delay: 0.4s;
  opacity: 0;
}

.forecast-item {
  display: flex;
  flex-direction: column;
  align-items: center;
  flex: 1;
}

.forecast-day {
  font-size: 10px;
  color: rgba(255, 255, 255, 0.6);
  margin-bottom: 2px;
}

.forecast-icon {
  font-size: 14px;
  margin-bottom: 2px;
}

.forecast-temp {
  font-size: 10px;
  font-weight: 500;
  color: rgba(255, 255, 255, 0.9);
}

@keyframes fadeIn {
  from {
    opacity: 0;
    transform: translateY(10px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}
</style>
