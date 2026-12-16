package com.neurotracee.netcheck

import com.neurotracee.netcheck.data.ReleaseDigest
import org.junit.Assert.assertTrue
import org.junit.Test

class ReleaseDigestTest {

    @Test
    fun parsesChineseAndEnglishSectionsWithLevel2EnglishHeading() {
        val body = """
            **中文** | [English](#release-notes-english)

            # 1.1.7.4 — Windows 菜单能点了，也能一键切中英文

            安卓 1.1.7.4、Windows 1.1.7.1，两端同时更新。

            ## Windows
            - 新增 `NetCheckMenu.ps1`，菜单可以鼠标点。

            ## 安卓
            - 日志页弹窗改成主题纯底。

            ## Release Notes (English)

            Android 1.1.7.4 and Windows 1.1.7.1, released together.

            **Windows** — a new menu opens in the same window.

            **Android** — dialogs use the theme flat colour.
        """.trimIndent()

        val d = ReleaseDigest.of(body)
        val zh = d.pick(false)
        val en = d.pick(true)
        assertTrue(zh != null && zh.brief.isNotBlank() && zh.items.isNotEmpty())
        assertTrue(en != null && en.brief.contains("Android 1.1.7.4"))
        assertTrue(zh!!.brief.startsWith("安卓 1.1.7.4"))
    }
}