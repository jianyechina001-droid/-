# 款研（趋势选款工具）

本地服装选款工作台，当前源码为 1.2.1（2026-12-01），对应同日已验证的 Windows 安装版；旧版安装不会自动更新。覆盖女装、男装、小童、大童，以及 27SS / 27AW 开发季节。

## 已包含的功能

- 品牌新增、网址修改、按人群批量导入、清空和备份；单次搜索任务支持最多 200 个品牌。
- 后台商品收录、分页与自动滚动、保存进度、定期更新。
- 两个不同品牌有限并行，同一域名串行。分类商品图先入库，详情后台补充。
- Edge 持久会话、常见 Cookie / 地区 / 订阅弹窗处理、开放网页组件内部读图。
- 403 / 429 / 人工验证等待重试，保留失败原因和收录进度。
- 83 类面料关键词（已撤下新增风格词），可同时组合最多 6 项；本地 FashionSigLIP 与 Qwen3-VL 图片复核、图片下载、收藏和趋势证据。
- 组合检索保留面料和品类条件，本地索引先按相关性排序，再取候选；文字命中只用于排序，不能代替 AI 图片复核。
- Pinterest 的本地 AI 检索词规划、可选浏览器导入助手。
- WGSN / POP 入口及连接接口。会员报告连接器尚未随此仓库提供，不能把网页登录视为已经接通报告。

## 开发运行

需要 Node.js 24；完整浏览器集成测试需要 Windows 上的 Edge 或 Chrome。

```powershell
npm run build
npm test
npm start
```

打开 http://127.0.0.1:4175/ 。可通过 `KUANYAN_PORT` 设置另一端口进行隔离验证。

仓库不包含 `.ai-runtime`。没有本地模型时，工作台和品牌配置仍可运行，AI 看图会显示引擎未就绪。需要完整 AI 功能时，将完整安装版的 `.ai-runtime` 复制到仓库根目录。运行环境中包含 Node、Python、Ollama 和模型文件，不需要 OpenAI API 密钥。

本地视觉服务默认使用 `127.0.0.1:11436`。首次模型初始化可能较慢；硬件需求见 [使用说明](使用说明.txt)。

## Edge 登录与收录

进入“品牌与来源 → Edge 登录与自动弹窗”，选择品牌并打开 Edge 完成首次登录，返回工作台点击“已完成，返回后台采集”。后续复用本机专用浏览器配置，不要求点击浏览器扩展。日常 Edge 里的登录状态不会自动复制到这个配置。

点击“一键收录所有品牌”后，保持本地服务运行。关闭网页后后台可继续；退出服务或关机后暂停，重新启动可续跑。分类图的 `detailsPending` 表示详情尚待读取，不能当作面料等字段已经核实。

## 编译 Windows 程序和安装包

安装器和启动器源码在 [packaging](packaging/) 中。Windows 自带的 .NET Framework 编译器可用于构建。

```powershell
# 生成款研.exe、退出款研.exe 和页面
powershell -NoProfile -ExecutionPolicy Bypass -File packaging/build-windows.ps1

# 从已有完整安装版的运行环境制作干净安装数据
python packaging/package-app.py --runtime-root 'D:\已有安装目录\.ai-runtime'

# 编译安装器，自动写入安装数据的 SHA-256 校验值
powershell -NoProfile -ExecutionPolicy Bypass -File packaging/build-windows.ps1 -PayloadPath releases/latest/Kuanyan-data.tar
```

将 `releases/latest` 中的安装器、安装数据和说明一起发送。安装器支持自选目录、校验安装数据及创建启动/退出桌面快捷方式。不要只发送安装器 EXE。

## 数据与限制

`.local-data` 存放个人记录和浏览器会话；`.ai-runtime/images` 存放图片缓存。这些目录、模型、密钥、日志、生成页面和安装包均不提交到 Git。仓库只携带公开品牌来源配置。

网站改版、特殊导航、登录过期、验证码及访问限制仍可能导致失败，不能保证任何新官网添加后都能收图。图片索引不等于图片已全部下载，也不等于服装分类或趋势已确认。视觉模型不能证明未来流行或真实销量，仍需来源证据和设计师复核。

此版本通过 84 项自动化测试、真实 Edge 交互测试及全新目录安装/启动验证；不是对所有网站或电脑配置的兼容保证。第三方组件说明见 [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt)。
