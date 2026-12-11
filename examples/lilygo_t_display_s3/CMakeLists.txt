cmake_minimum_required(VERSION 3.16)
set(EXTRA_COMPONENT_DIRS "${CMAKE_CURRENT_LIST_DIR}/../..")
if(LILYGO_NATIVE_WS)
  set(SDKCONFIG_DEFAULTS "sdkconfig.defaults;sdkconfig.defaults.ws")
endif()
# Reuse pinned source libraries when IDF_COMPONENT_MANAGER is disabled.
if(DEFINED ENV{IDF_COMPONENT_MANAGER} AND "$ENV{IDF_COMPONENT_MANAGER}" STREQUAL "0")
  list(APPEND EXTRA_COMPONENT_DIRS
    "${CMAKE_CURRENT_LIST_DIR}/managed_components/lvgl__lvgl"
    "${CMAKE_CURRENT_LIST_DIR}/managed_components/espressif__cbor")
endif()
include($ENV{IDF_PATH}/tools/cmake/project.cmake)
project(nacborui_lilygo)
target_compile_definitions(__idf_espressif__cbor PRIVATE CBOR_PARSER_MAX_RECURSIONS=64)
