# Документация NaCBORUIforLVGL

У английской и русской версий руководства общее базовое имя. Английская версия — `name.md`, русская — `name.ru.md`. При обновлении проверяем ссылки на обе версии.

[English overview](../Readme.md) · [Обзор на русском](../Readme.ru.md) · [Лицензии](../LICENSES.md)

## Запуск и примеры

- Подключение из Git через ESP-IDF и Node.js — [EN](readme_git_dependency.md) · [RU](readme_git_dependency.ru.md).

- [Каталог примеров](../examples/README.md)
- Wi-Fi в сетевых ESP-IDF примерах — [EN](readme_demo_wifi.md) · [RU](readme_demo_wifi.ru.md).
- [Среда разработки](readme_development_environment.ru.md)
- [Windows: проигрыватель и системная телеметрия](readme_windows_player.ru.md)
- [Windows: графика LVGL и пример пульта](readme_graphics.ru.md)
- [7″ S3 RGB: приборная панель и веб-редактор](../examples/s3_style_lab/README.md)
- [LilyGO T-Display-S3: компактный дисплей и USB](../examples/lilygo_t_display_s3/README.md)
- [Штатный Designer Windows/Android](readme_maui_designer.ru.md)

## Разметка, стили и данные

- [Архитектура](readme_architecture.ru.md) · [Публичные заголовки](../include/lvgl_cbor/README.md)
- [Модель экрана](readme_screen_model.ru.md) · [Исполнитель экранов](readme_screen_runtime.ru.md)
- [Проекты, сохранение и предпросмотр](readme_projects.ru.md)
- [Вложенные страницы и навигация](readme_page_composition.ru.md)
- [Общие форматы и условия](readme_presentations.ru.md) · [EN](readme_presentations.md)
- [Биндинги и события](readme_bindings.ru.md) · [Каталог данных и история](readme_data_catalog.ru.md)
- [Схемы и стек стилей](readme_appearance.ru.md) · [Нативные компоненты](readme_native_components.ru.md)
- Цветовые схемы, статусы и контраст — [RU](readme_color_contrast.ru.md) · [EN](readme_color_contrast.md).
- [Протокол стилей](readme_style_protocol.ru.md) · [Индексы ABI](readme_style_indices.ru.md)
- [Курсорный исполнитель v3](readme_fast_executor.ru.md)
- [Матрица стилей LVGL 9.6](style_matrix_lvgl_9_6.html) · [API виджетов LVGL 9.6](widget_api_lvgl_9_6.html)

## Редакторы и подключения

- [Веб-редактор: свойства, модули, файлы и CSS](readme_modules_files_css_mcp.ru.md)
- [Встраивание Vue-компонентов](readme_vue_components.ru.md) · [Редактор стилей](readme_style_editor.ru.md)
- [Режимы Designer](readme_designer_connections.ru.md) · [Ключи и локальные настройки](readme_designer_storage.ru.md)
- Развитие редактора Designer: границы и предлагаемые рабочие режимы — [RU](plans/PLAN_20261115_designer-workspaces.ru.md) · [EN](plans/PLAN_20261115_designer-workspaces.md).
- Первый этап Editor: реализация и проверки — [RU](reviews/REVIEW_20261115_designer-editor.ru.md) · [EN](reviews/REVIEW_20261115_designer-editor.md).
- [Прямой API и опциональный MCP](readme_mcp.ru.md) · [Встроенный Windows MCP](readme_windows_native_mcp.ru.md)
- [Авторинг через модель](readme_assistant_design.ru.md)
- [Живой кадр LVGL, ввод и снимки через MCP](readme_display_feedback.ru.md)
- [Диагностика раскладки](readme_layout_debug.ru.md)
- [Windows API](readme_windows_api.ru.md) · [Нативный HTTP/WS на NaWServer](readme_nawserver_tcp.ru.md)

## Разработка и история

- [Замеры Flash, RAM, PSRAM и отклика S3](readme_memory.ru.md)
- [Источники и лицензии](readme_sources.ru.md)
- [Модель проекта SeMaps](readme_semaps.ru.md)
- [Проверки и измерения по датам](reviews/README.md)
- [Архитектурные решения](adr/) · [Планы](plans/) · [Идеи](ideas/)

Датированные документы фиксируют состояние на момент проверки. Текущие
команды запуска и возможности описаны в руководствах выше. Публичные сетевые
примеры используют условные адреса и идентификаторы.
