# Документация NaCBORUIforLVGL

[English](README.md) · [Обзор на английском](../Readme.md) · [Обзор на русском](../Readme.ru.md) · [Лицензии](../LICENSES.md)

У английской и русской версий руководства общее базовое имя: `<stem>.md` (EN) и `<stem>.ru.md` (RU). Правила жанров, зон и именования описаны в [`agents/documentation.md`](../agents/documentation.md) и [`ADR_20261217_docs_genres-and-naming`](adr/ADR_20261217_docs_genres-and-naming.ru.md).

## Запуск и примеры

- Подключение из Git через ESP-IDF, PlatformIO и Node.js — [RU](readme_git_dependency.ru.md) · [EN](readme_git_dependency.md)
- [Каталог примеров](../examples/README.md)
- Wi-Fi в сетевых ESP-IDF примерах — [RU](readme_demo_wifi.ru.md) · [EN](readme_demo_wifi.md)
- Среда разработки — [RU](readme_development_environment.ru.md) · [EN](readme_development_environment.md) · Общая ESP-IDF 5.5.6 — [RU](readme_shared_idf.ru.md) · [EN](readme_shared_idf.md)
- Windows: проигрыватель и системная телеметрия — [RU](readme_windows_player.ru.md) · [EN](readme_windows_player.md)
- Windows: графика LVGL и пример пульта — [RU](readme_graphics.ru.md) · [EN](readme_graphics.md)
- [7″ S3 RGB: приборная панель и веб-редактор](../examples/s3_style_lab/README.md) · Демоданные и размеры страниц — [RU](readme_demo_events.ru.md) · [EN](readme_demo_events.md)
- [LilyGO T-Display-S3: компактный дисплей и USB](../examples/lilygo_t_display_s3/README.md)
- [Самостоятельный Designer Windows/Android (NaCBORUIDesigner)](https://github.com/NaBrIks/NaCBORUIDesigner)

## Разметка, стили и данные

- Архитектурные заметки первого этапа — [RU](readme_architecture.ru.md) · [EN](readme_architecture.md) · [Публичные заголовки](../include/lvgl_cbor/README.md)
- Ранние требования — [RU](readme_requirements.ru.md) · [EN](readme_requirements.md)
- Модель экрана — [RU](readme_screen_model.ru.md) · [EN](readme_screen_model.md) · Исполнитель экранов — [RU](readme_screen_runtime.ru.md) · [EN](readme_screen_runtime.md)
- Проекты, сохранение и предпросмотр — [RU](readme_projects.ru.md) · [EN](readme_projects.md) · Хранилище каталога — [RU](readme_project_storage.ru.md) · [EN](readme_project_storage.md)
- Вложенные страницы и навигация — [RU](readme_page_composition.ru.md) · [EN](readme_page_composition.md)
- Общие форматы и условия — [RU](readme_presentations.ru.md) · [EN](readme_presentations.md)
- Биндинги и события — [RU](readme_bindings.ru.md) · [EN](readme_bindings.md) · Каталог данных и история — [RU](readme_data_catalog.ru.md) · [EN](readme_data_catalog.md)
- Схемы и стек стилей — [RU](readme_appearance.ru.md) · [EN](readme_appearance.md) · Нативные компоненты — [RU](readme_native_components.ru.md) · [EN](readme_native_components.md)
- Цветовые схемы, статусы и контраст — [RU](readme_color_contrast.ru.md) · [EN](readme_color_contrast.md)
- Обязательные принципы интерфейса — [RU](readme_ui_principles.ru.md) · [EN](readme_ui_principles.md)
- Общие сервисы и возможности — [RU](readme_runtime_services.ru.md) · [EN](readme_runtime_services.md) · Протокол стилей — [RU](readme_style_protocol.ru.md) · [EN](readme_style_protocol.md)
- Индексы ABI стилей — [RU](readme_style_indices.ru.md) · [EN](readme_style_indices.md) · Курсорный исполнитель v3 — [RU](readme_fast_executor.ru.md) · [EN](readme_fast_executor.md)
- [Матрица стилей LVGL 9.6](style_matrix_lvgl_9_6.html) · [API виджетов LVGL 9.6](widget_api_lvgl_9_6.html)

## Редакторы, авторинг и подключения

- Веб-редактор: свойства, модули, файлы и CSS — [RU](readme_modules_files_css_mcp.ru.md) · [EN](readme_modules_files_css_mcp.md)
- Встраивание Vue-компонентов — [RU](readme_vue_components.ru.md) · [EN](readme_vue_components.md) · Редактор стилей — [RU](readme_style_editor.ru.md) · [EN](readme_style_editor.md)
- Пояснения свойств редактора — [RU](readme_property_help.ru.md) · [EN](readme_property_help.md) · Браузерный CSS-симулятор — [RU](readme_simulator.ru.md) · [EN](readme_simulator.md)
- Прямой API и опциональный MCP — [RU](readme_mcp.ru.md) · [EN](readme_mcp.md) · Встроенный Windows MCP PoC — [RU](readme_windows_native_mcp.ru.md) · [EN](readme_windows_native_mcp.md)
- Авторинг через модель — [RU](readme_assistant_authoring.ru.md) · [EN](readme_assistant_authoring.md)
- Живой кадр LVGL, ввод и снимки через MCP — [RU](readme_display_feedback.ru.md) · [EN](readme_display_feedback.md)
- Диагностика раскладки — [RU](readme_layout_debug.ru.md) · [EN](readme_layout_debug.md)
- Windows HTTP/WS API — [RU](readme_windows_api.ru.md) · [EN](readme_windows_api.md) · Стек TCP HTTP/WS на NaWServer — [RU](readme_nawserver_tcp.ru.md) · [EN](readme_nawserver_tcp.md)

## Разработка, история и правила для агентов

- Замеры Flash, RAM, PSRAM и отклика S3 — [RU](readme_memory.ru.md) · [EN](readme_memory.md)
- Источники и лицензии — [RU](readme_sources.ru.md) · [EN](readme_sources.md)
- Стиль исходного кода C/C++ — [RU](readme_code_style.ru.md) · [EN](readme_code_style.md)
- Модель проекта SeMaps — [RU](readme_semaps.ru.md) · [EN](readme_semaps.md)
- [Проверки и измерения по датам](reviews/README.ru.md) · [Идеи и предложения](ideas/README.ru.md) · [Архитектурные решения](adr/) · [Планы](plans/)
- План режимов Designer до выноса (закрыт) — [RU](plans/PLAN_20261115_designer_workspaces-and-editing.ru.md) · [EN](plans/PLAN_20261115_designer_workspaces-and-editing.md)
- Первый этап Editor в Designer (история до выноса) — [RU](reviews/REVIEW_20261115_designer_editor-first-slice.ru.md) · [EN](reviews/REVIEW_20261115_designer_editor-first-slice.md)
- **Правила для агентов (`agents/`, только EN):** [documentation.md](../agents/documentation.md) · [architecture.md](../agents/architecture.md) · [ui-principles.md](../agents/ui-principles.md) · [code_style.md](../agents/code_style.md)

Датированные документы фиксируют состояние на момент проверки. Текущие команды запуска и возможности описаны в руководствах выше. Публичные сетевые примеры используют условные адреса и идентификаторы.
