# TetherTray — قیمت تتر کنار ساعت ویندوز

[GitHub repository](https://github.com/mansourjabin/tether-tray-windows)

یک برنامهٔ مستقل و سبک برای نمایش قیمت USDT/IRT به تومان در System Tray ویندوز ۱۰ و ۱۱.

## امکانات

- دریافت قیمت از API عمومی نوبیتکس، بدون کلید API
- به‌روزرسانی هر ۱۰ دقیقه
- نمایش عدد گرد‌شده روی آیکن و قیمت کامل با کلیک
- تغییر رنگ آیکن با افزایش یا کاهش قیمت
- نصب برای کاربر فعلی و اجرای خودکار با ویندوز
- بدون تبلیغات، تله‌متری یا اطلاعات حساب

## دانلود و نصب

از بخش Releases فایل `TetherTray-Setup.exe` را دانلود و اجرا کنید. برنامه در `%LOCALAPPDATA%\TetherTray` نصب می‌شود و پس از ورود به ویندوز خودکار اجرا خواهد شد. دسترسی Administrator لازم نیست.

نسخهٔ پرتابل `TetherTray.exe` نیز در Release موجود است.

> فایل‌ها فعلاً امضای دیجیتال تجاری ندارند و ممکن است SmartScreen بار اول هشدار نشان دهد. SHA-256 را با `SHA256SUMS.txt` مقایسه کنید.

## ساخت از سورس

در Windows PowerShell اجرا کنید:

```powershell
powershell -ExecutionPolicy RemoteSigned -File .\Build.ps1
```

خروجی در پوشهٔ `dist` ساخته می‌شود.

## Data source

[Nobitex public API](https://apidocs.nobitex.ir/). Prices are informational and not financial advice.

## License

MIT
