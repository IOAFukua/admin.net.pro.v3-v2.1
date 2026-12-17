<template>
  <div>
    <SectionTitle :title="$t('setting.color.title')" class="mt-10" />
    <div class="-mr-4">
      <div class="flex flex-wrap">
        <div
          v-for="color in configOptions.mainColors"
          :key="color"
          class="flex items-center justify-center size-[23px] mr-4 mb-2.5 cursor-pointer rounded-full transition-all duration-200 hover:opacity-85"
          :style="{ background: `${color} !important` }"
          @click="selectThemeColor(color)"
        >
          <ArtSvgIcon icon="ri:check-fill" class="text-base !text-white" v-if="color === systemThemeColor" />
        </div>
      </div>
    </div>
    <div style="margin: 10px 0">
      <el-button style="width: 100%" size="default" type="primary" ref="onColorRef" @click="state.onColorSet = true">
        {{ $t('setting.color.moreColors') }}
      </el-button>
    </div>
    <el-dialog v-model="state.onColorSet" append-to-body center>
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle">
            <ele-MagicStick />
          </el-icon>
          <span> {{ $t('setting.color.chineseTraditionalColors') }} </span>
        </div>
      </template>
      <div style="height: 70vh; overflow-y: scroll; overflow-x: hidden">
        <el-row :gutter="20">
          <el-col :xs="6" :sm="4" :md="4" :lg="4" :xl="3" class="mb15" v-for="(i, index) in chineseColorArr" :key="index" @click="cliChineseColor(i.hex)">
            <div class="traditionalColors" :style="'background:' + i.hex">
              <el-icon class="traditionalColors-circleCheck" v-if="systemThemeColor == i.hex" size="20" color="#fff"><ele-CircleCheck /></el-icon>
            </div>
            <div class="traditionalColors-chines mt10" style="cursor: grab">{{ i.name }}</div>
            <div class="traditionalColors-chines" style="cursor: grab; color: gray">{{ i.hex }}</div>
          </el-col>
        </el-row>
      </div>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
  import SectionTitle from './SectionTitle.vue'
  import { useSettingStore } from '@/store/modules/setting'
  import { useSettingsConfig } from '../composables/useSettingsConfig'
  import { useSettingsHandlers } from '../composables/useSettingsHandlers'
  import { storeToRefs } from 'pinia'
  import chineseColorArr from './colors.json'
  import { ElMessage } from 'element-plus'
  import { getAPI } from '@/utils/axios-utils'
  import { SysTenantApi } from '@/api-services/system/api'
  import { loadSysInfo } from '@/utils/sysInfo'

  const settingStore = useSettingStore()
  const { systemThemeColor } = storeToRefs(settingStore)
  const { configOptions } = useSettingsConfig()
  const { colorHandlers } = useSettingsHandlers()

  const state = reactive({
    onColorSet: false
  })

  // 通用主题色选择函数
  const selectThemeColor = async (color: string) => {
    try {
      // 1. 先拿到系统配置
      const sysInfo = await getAPI(SysTenantApi)
        .apiSysTenantSysInfoTenantIdGet(0)
        .then((res) => res.data.result ?? {})

      // 2. 把 themeColor 的值替换成选中的颜色
      sysInfo.themeColor = color

      // 3. 调用保存接口
      await getAPI(SysTenantApi).apiSysTenantSaveSysInfoPost(sysInfo)

      // 4. 更新系统配置
      await loadSysInfo(sysInfo.tenantId)

      // 5. 同时更新本地主题设置
      colorHandlers.selectColor(color)
    } catch (error) {
      ElMessage.error('保存主题颜色失败')
    }
  }

  // 更换主题色
  const cliChineseColor = async (e: any) => {
    await selectThemeColor(e)
  }
</script>

<style scoped lang="scss">
  .traditionalColors {
    height: 50px;
    position: relative;
  }
  .traditionalColors-chines {
    text-align: center;
  }
  .traditionalColors-circleCheck {
    position: absolute;
    left: calc(50% - 10px);
    top: calc(50% - 10px);
  }
  :deep(#color-box) {
    .el-dialog__body {
      padding: 0 !important;
    }
  }
</style>
