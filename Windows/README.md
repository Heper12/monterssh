# Monterssh для Windows 11

Отдельное WPF-приложение для Windows 11. Общие проекты импортируются из прежнего data.json; настройки Windows хранятся в %APPDATA%\Monterssh\projects.json, журнал — в events.json. В репозитории нет серверной конфигурации.

## Подготовка

Установите WinFsp и SSHFS-Win. В PowerShell:

    winget install --id WinFsp.WinFsp
    winget install --id SSHFS-Win.SSHFS-Win

Проверьте встроенный OpenSSH Client в «Параметры → Система → Дополнительные компоненты» и подключение обычной командой ssh user@server.

Для первого соединения проверьте отпечаток host key. Приложение требует StrictHostKeyChecking=yes и само не принимает новый серверный ключ.

SSHFS-Win использует id_rsa в %USERPROFILE%\.ssh для подключения с ключом. Публичный ключ id_rsa.pub из macOS-конфига импортируется как пара id_rsa. Ключ с passphrase в базовом режиме SSHFS-Win не поддерживается. Для другого ключа добавьте alias в %USERPROFILE%\.ssh\config, например:

    Host client-prod
        HostName server.example.com
        User deploy
        Port 2222
        IdentityFile C:/Users/you/.ssh/client_ed25519
        IdentitiesOnly yes

В проекте задайте адрес сервера и порт, а в поле «SSH alias» — client-prod. Alias и private key остаются только на этом компьютере.

## Сборка

Установите .NET 8 SDK, откройте PowerShell в папке проекта и выполните:

    .\Windows\scripts\publish-windows.ps1

Переносимый self-contained exe появится в Windows\dist\win-x64\Monterssh.exe; .NET отдельно устанавливать на целевой компьютер не нужно. Для сборки ARM64 укажите runtime win-arm64.

## Подключения

Windows монтирует SSHFS как буквы дисков (D:–Z:). При импорте старые имена точек сохраняются как имена проектов, а буква выбирается при подключении. Если предпочтительная буква занята, приложение берёт свободную; доступные сетевые буквы и локальные тома оно не перезаписывает. Доступно до 23 подключений одновременно.

«Отключить все» спрашивает подтверждение и отключает только активные SSHFS диски. Обычный выход из приложения не отключает подключённые диски. Пароли и приватные ключи приложение не хранит.

## Проверка

    dotnet build .\Windows\Monterssh.Windows\Monterssh.Windows.csproj -c Release

Windows-сборка и реальное SSHFS тестирование должны выполняться на Windows 11. Репозиторий на macOS не содержит .NET SDK.
