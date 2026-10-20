# IranMapProxy

یک سرویس سبک ASP.NET Core برای نمایش نقشه ایران با رابط کاربری فارسی و کش‌کردن تایل‌های OpenStreetMap روی دیسک.

## امکانات

- نمایش نقشه ایران با Leaflet و رابط راست‌به‌چپ
- دریافت تایل‌ها از سرورهای OpenStreetMap در صورت نبودن در کش
- کش محلی تایل‌ها در مسیر `TileCache/{z}/{x}/{y}.png`
- سه بار تلاش مجدد برای خطاهای موقت شبکه
- API برای سلامت سرویس، آمار کش و پاک‌کردن کش

## نیازمندی‌ها

- .NET SDK 9 یا جدیدتر
- دسترسی اینترنت برای دریافت تایل‌هایی که در کش محلی وجود ندارند

## اجرا

```bash
dotnet restore
dotnet run --project IranMapProxy/IranMapProxy.csproj
```

سرویس روی `http://localhost:5000` اجرا می‌شود.

## مسیرها

| مسیر | روش | توضیح |
|---|---|---|
| `/` | GET | رابط نقشه |
| `/tile/{z}/{x}/{y}` | GET | تایل نقشه با کش محلی |
| `/health` | GET | بررسی سلامت سرویس |
| `/api/cache-stats` | GET | تعداد و حجم تایل‌های کش‌شده |
| `/api/clear-cache` | DELETE | پاک‌کردن کش تایل‌ها |

## نکات انتشار

پوشه `TileCache` در Git نگهداری نمی‌شود و هنگام اجرا به‌صورت خودکار ساخته می‌شود. تایل‌ها از OpenStreetMap دریافت می‌شوند؛ هنگام استفاده و انتشار سرویس، [سیاست استفاده از تایل‌های OpenStreetMap](https://operations.osmfoundation.org/policies/tiles/) و الزام attribution را رعایت کنید.

## ساخت نسخه انتشار

```bash
dotnet publish IranMapProxy/IranMapProxy.csproj -c Release -o ./publish
```

## مجوز

برای این پروژه هنوز فایل مجوز تعیین نشده است. پیش از انتشار عمومی، مجوز مناسب پروژه را انتخاب و فایل `LICENSE` را اضافه کنید.
