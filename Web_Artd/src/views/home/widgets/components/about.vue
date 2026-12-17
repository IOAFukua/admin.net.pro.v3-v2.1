<template>
  <el-card shadow="hover" header="关于项目" class="item-background">
    <template #header>
      <el-icon style="display: inline; vertical-align: middle"> <ele-QuestionFilled /> </el-icon>
      <span> 关于项目 </span>
    </template>
    <p> Admin.NET 是一个基于 .NET 8.0 的开源后台管理系统，提供完整的权限管理、工作流、报表等功能。 </p>
    <p>
      <a href="https://gitee.com/zuohuaijun/Admin.NET.git" target="_blank">
        <img src="https://gitee.com/zuohuaijun/Admin.NET/badge/star.svg?theme=dark" alt="star" style="vertical-align: middle" />
        <img src="https://gitee.com/zuohuaijun/Admin.NET/badge/fork.svg?theme=dark" alt="fork" style="vertical-align: middle" />
        <img src="https://img.shields.io/badge/license-MIT-yellow" alt="license" style="vertical-align: middle" />
      </a>
    </p>
  </el-card>
</template>

<script lang="ts">
  export default {
    title: 'About Project',
    icon: 'ele-QuestionFilled',
    description: '点个星星支持一下'
  }
</script>
<script setup lang="ts" name="about"></script>

<style scoped>
  .item-background p {
    color: #999;
    margin-top: 10px;
    line-height: 1.8;
    /* height: 100px; */
  }

  .item-background p a {
    display: flex;
    align-items: center;
    gap: 10px;
    flex-wrap: wrap;
  }

  .item-background p a img {
    display: inline-block;
  }
</style>
