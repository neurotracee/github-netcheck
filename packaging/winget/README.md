# winget 清单（`neurotracee.NetCheck`）

这里的文件是提交给 [microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs) 的清单副本，
路径要和仓库里完全一致：`manifests/n/neurotracee/NetCheck/<版本>/`。

- 已提交：PR #504261（对应 issue #495862；早先的 #495864 因分支改名被误关，已在那边留言指向新单）
- 校验：`winget validate --manifest packaging\winget\manifests\n\neurotracee\NetCheck\<版本>`
- 只在本机装一次试试（需要管理员开 `winget settings --enable LocalManifestFiles`）：
  `winget install -m packaging\winget\manifests\n\neurotracee\NetCheck\<版本>`

## 发新版时怎么改

1. 先发 Release（zip 里的 `netcheck.exe` 必须在），拿到新的 zip 字节数与 SHA-256。
2. 复制上一版的目录，改成新版本号，把 `InstallerUrl` 的 tag 段和 `InstallerSha256` 换成新的。
3. `PackageVersion` 三处（version / installer / 两个 locale）一起改。
4. 推一份到 fork，向 winget-pkgs 提 PR；合并后 `winget upgrade` 才会看到新版本。

## 为什么是 zip + portable

winget 社区仓库只收 MSI / MSIX / APPX / EXE，不接受脚本安装器。包里带一个 6,656 B 的
`netcheck.exe` 启动器（源码 `windows/launcher/netcheck.cs`），外层用 `InstallerType: zip`、
内层 `NestedInstallerType: portable`。

`ArchiveBinariesDependOnPath: true` 让 winget 直接把解压目录加进 PATH、不再建符号链接，
这样 exe 能找到同目录的 `netcheck.ps1`；即使旧客户端仍然建了链接，启动器也会先用
`GetFinalPathNameByHandle` 把真实路径解出来再找脚本。
