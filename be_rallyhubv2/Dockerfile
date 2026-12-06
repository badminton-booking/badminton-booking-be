# Giai đoạn 1: build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# chép riêng các file .csproj trước: chỉ khi package đổi thì bước restore mới chạy lại(tận dụng cache)
COPY be_rallyhubv2.contract/be_rallyhubv2.contract.csproj be_rallyhubv2.contract/
COPY be_rallyhubv2.domain/be_rallyhubv2.domain.csproj be_rallyhubv2.domain/
COPY be_rallyhubv2.application/be_rallyhubv2.application.csproj be_rallyhubv2.application/
COPY be_rallyhubv2.infrastructure/be_rallyhubv2.infrastructure.csproj be_rallyhubv2.infrastructure/
COPY be_rallyhubv2.persistence/be_rallyhubv2.persistence.csproj be_rallyhubv2.persistence/
COPY be_rallyhubv2.presentation/be_rallyhubv2.presentation.csproj be_rallyhubv2.presentation/
COPY be_rallyhubv2.api/be_rallyhubv2.api.csproj be_rallyhubv2.api/
RUN dotnet restore be_rallyhubv2.api/be_rallyhubv2.api.csproj

# Docker cache chạy theo lớp: sửa code C# không làm restore packgae chạy lại
COPY . .
RUN dotnet publish be_rallyhubv2.api/be_rallyhubv2.api.csproj -c Release -o /app --no-restore /p:UseAppHost=false

# ---- Giai đoạn 2: chạy (chỉ có runtime, nhẹ hơn nhiều) ----
# image cuối cùng chỉ có runtime, không có SDK và mã nguồn, nhỏ và an toàn hơn
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app .


# Không chạy bằng root
# Image aspnet:8.0 đã có sẵn user app (không phải root)
USER app

# Render cấp cổng qua biến PORT (mặc định 10000). Máy local không có PORT thì dùng 10000.
# Render báo cổng qua PORT (mặc định 10000); phải nghe 0.0.0.0 chứ không phải local host, nếu không proxy
    #của Render sẽ không vào được
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-10000} exec dotnet be_rallyhubv2.api.dll"]