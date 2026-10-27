# JmParser

当前发布：`v1.3.5`。本版本使用 SDK `0.9.8`，需要宿主 `0.9.8` 的新 ABI；旧宿主不兼容。

JM 漫画解析插件，通过 `#jm <号码>` 下载漫画并生成 PDF，可选上传到 QQ 群文件或注册临时预览链接。

运行要求：宿主最低版本 0.9.8，ShiroBot API 0.9.2；使用 ShiroBot.SDK 0.9.8。QQ 群文件上传通过 `IQFileApi` 能力探测。

配置通过宿主统一接口应用；保存后等待应用完成。修改 config.toml 也由宿主监听并应用，无需重新加载插件。

## PDF 预览地址

选择 `output_mode = "url"` 或 `"both"`，可设置 `preview_public_base_url = "https://jm.example.com"`，留空继承宿主公开地址。域名或实际 IP 可带端口；若填写完整 URL，只取协议、域名和端口，路径后缀自动生成。链接格式为 `https://jm.example.com/plugin/JmParser/随机标识`，保留原有过期、文件清理和卸载失效行为。

监听仍在宿主 `[api].listen_urls` 配置，例如 `["http://0.0.0.0:7001"]`。`0.0.0.0` 表示监听所有网卡，不能作为发给用户的公开地址；域名需代理到此宿主。预览通过已有的宿主插件路由接口提供，不需要更新宿主或 SDK。

可用 `preview_path_name = "jm"` 自选内部路径名称。开启 `preview_use_root_path = true` 后，公开链接为 `https://jm.qwq.lu:6/随机标识`，必须填写 `preview_public_base_url` 并配置反向代理。地址省略协议时默认 HTTPS，HTTP 地址请显式填写 `http://`。

例如 Nginx 已在此域名和端口上监听，可配置：

```nginx
location / {
    proxy_pass http://127.0.0.1:7001/plugin/jm/;
}
```

上例把公开 `/fmdt` 转发到宿主 `/plugin/jm/fmdt`。`preview_path_name` 必须与 Nginx 转发路径一致；修改路径名称后，旧链接的反代规则需保留到旧链接过期。关闭开关则发送完整 `/plugin/jm/随机标识` 路径。

## 回复下载 PDF

在 `output_mode = "url"` 或 `"both"` 时，引用回复带预览链接的完成消息 `dl`，直接发送已生成的本地 PDF。仅机器人管理员（宿主 `Context.IsAdmin`，含所有者）可用，每次按回复者当前身份检查；普通成员仍可生成和预览。回复关联跟随文件保留时长，关闭自动清理时为 60 分钟；插件卸载后失效，缓存不存在时提示重新解析。支持大小写和前后空格。
