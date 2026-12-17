# 设置 .NET 10 运行时基础镜像（基于 Ubuntu 24.04 Noble，包含 bash shell）
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble

# 设置容器默认目录
WORKDIR /app

# 设置容器监听端口
EXPOSE 5005

# 设置语言/区域设置环境变量
ENV LANG=zh-Hans

# 设置时区环境变量为亚洲/上海（北京时间 UTC+8）
ENV TZ=Asia/Shanghai

# 创建时区软链接并写入时区配置文件（使时区设置生效）
RUN ln -snf /usr/share/zoneinfo/$TZ /etc/localtime && echo $TZ > /etc/timezone

# 更新包管理器并安装 procps 软件包
# RUN apt-get update && apt-get install -y procps

# 设置 ASP.NET Core 运行环境为生产模式
# 会禁用开发者异常页、启用生产优化配置等
ENV ASPNETCORE_ENVIRONMENT=Production

# 复制当前目录所有文件到容器
COPY . .

# 设置容器启动时的默认执行命令
ENTRYPOINT ["dotnet", "Admin.NET.Web.Entry.dll"]