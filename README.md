# FrameDataCompareTool

数据比对工具：按帧逐 bit 比对两个二进制数据文件，统计误码个数与误码率。

## 功能

- 选择标准文件与比较文件（文件夹图标按钮打开文件对话框）
- 按帧长分帧，比较文件每帧与标准文件第一帧的指定区间逐 bit 异或
- 统计误码 bit 数与误码率（本轮误码 bit / 本轮已比较 bit）
- 后台线程异步比较，进度条实时更新，"停止"可即时中止并保留已统计数据
- 末尾不足一帧的数据忽略

## 参数

| 参数 | 说明 |
| --- | --- |
| 帧长(Byte) | 每帧字节数，标准文件取第一帧作为基准 |
| 比较起始位置(Byte) | 每帧内跳过的字节数 |
| 比较长度(Byte) | 每帧内参与比较的字节数（起始位置 + 比较长度 ≤ 帧长） |
| 误码个数(bit) | 逐 bit 异或结果中不同的 bit 总数 |
| 误码率 | 误码 bit 数 / 本轮已比较 bit 数，科学计数法显示 |

## 构建

环境：.NET 8 SDK（Windows）

```bash
dotnet build -c Release
```

生成可独立运行的单文件 exe（无需安装 .NET 运行时）：

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

产物位于 `bin/Release/net8.0-windows/win-x64/publish/`。

## Release

`v1.0.0` 提供独立 exe，下载后双击即可运行。

## License

本项目采用 [MIT License](LICENSE)。
