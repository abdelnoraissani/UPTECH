# UPTECH
برنامج Windows محلي لتسيير السوبيرات، بواجهة عربية RTL وهوية احترافية.

## النسخة الحالية

- شاشة لوحة القيادة.
- قاعدة بيانات محلية داخل WebView2 باستخدام IndexedDB.
- إدارة المنتجات والمخزون.
- إدخال الباركود من قارئ USB (يعمل كلوحة مفاتيح).
- نقطة بيع أولية وإتمام البيع.
- واجهة UPTECH وشعار SVG.
- بناء ملف `UPTECH.exe`.

## البناء

شغّل PowerShell:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\build.ps1
```

يتضمن المثبت الأوفلاين WebView2 Runtime للعمل بدون إنترنت.
