# Proposal: In-Project Images and Resource References

[Русский](IDEA_20261107_core_image-resources.ru.md)
Status: owner direction 2026-11-07; specific wire contract not yet adopted.
Target focus: MCUs and LVGL's own decoders. A custom graphics format is not needed.

## Two Sources, One Image Interface

1. Inline: a CBOR byte string with image data plus a description of its format.
   The JSON representation needs an explicit way to encode bytes, such as base64;
   common codecs convert it to CBOR bytes. Over the wire, base64 is not required.
2. Reference: a registered resource name or URI, such as `fs://hand.gif`.
   The application resolves the URI through a pre-attached source/driver.
   After resolution, the renderer receives an ordinary LVGL image source.

Specific CBOR keys/numbers are not fixed yet. In the existing screen ABI,
`image.src` accepts the name of an already registered resource; inline bytes and `fs://`
are not yet a supported project extension. The gallery demonstrates real
LVGL decoders on registered C++ resources and MEMFS, and does not present this as a finished
portable resource-upload API.

A reference does not grant arbitrary filesystem access. Sources,
the FS root, and allowed URI schemes are declared by the application. An MCU needs a bounded
resolver and owned lifetime, without a background network loader or a second image engine.

## Formats Are Chosen by Task

| Format | Reasonable use | Cost and limits |
| --- | --- | --- |
| LVGL BIN / prepared native pixels | Predictable UI loading, icons, backgrounds | Size is determined by the color format; header version/endianness must match |
| PNG | Pictures and icons with transparency | Compressed storage; decoding requires CPU/RAM |
| JPEG | Photos and rich/patterned backgrounds | No alpha, lossy; limits depend on the chosen LVGL decoder |
| GIF | Simple frame animation | Decoded canvas and animation state consume RAM, even for a small file |
| SVG | Scalable outlines/icons | Supported LVGL subset and vector renderer; noticeable software cost |

There is no universal "best" format. For a weak MCU, it is often sensible to prepare
a static complex SVG into a raster on PC. Variable lines, arcs, and charts should remain
LVGL geometry; an antialiased curve can be discretized in advance.

## What MCP Should See

Capabilities must report enabled decoders and URI schemes, and the resource catalog must report
name/type, format, dimensions, presence of alpha/animation, length, and origin. Output
is filtered/paginated like the other catalogs. Descriptions do not copy the image payload
itself into every discovery response. Application-declared resources remain separate
from dynamic `DataRegistry` measurements.

## Memory and Lifecycle

Before allocation, check bytes, width/height, pixel count, color format,
available decoder, and the budget of the unpacked image/frame. A file of a few
kilobytes can require a large decoded buffer. Separately limit
animations, cache, and the number of simultaneously used resources.

An inline buffer must live at least as long as all objects and decoder caches using it.
Switching projects releases resources after child objects; the URI cache has an explicit
policy. An unsupported format yields an error/placeholder rather than being substituted
with another image. Checks are performed first in the Windows demo on real LVGL, then
on the MCU with the same format and actual limits.

See [LVGL graphics](../readme_graphics.md).

## Off-MCU Image Preparation — 2026-11-08 Clarification

Direction under test: convert selected images into a supported
LVGL BIN on PC / in the browser client, then in the future use the same contract on Android.
On the MCU, the common resource resolver and native-format loading remain. This is a plan,
not an implemented upload API or built-in studio converter.

The BIN version for the target LVGL, color format, alpha, dimensions,
stride, and byte order must be pinned; the result must be verified with real LVGL, not just in the browser.
Do not invent a separate format. Static complex images can be pre-rasterized;
dynamic vector controls, labels, hit areas, and events must remain components.
Turning an entire page into a single picture does not fulfill the goal of a descriptive UI.

For initial model experiments, use already registered resources.
A reference image is sent to the model for analysis, but is not treated as a firmware
resource. Converting and delivering new assets is a separate part after adopting
the resource contract, without a second HTTP stack and without duplicating the project codec.
