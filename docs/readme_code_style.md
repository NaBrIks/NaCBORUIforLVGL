# Source Code Style

[Русский](readme_code_style.ru.md)

## Automatic Formatting

Use Uncrustify 0.83.0_f with the root `uncrustify.cfg`.
Indentation is Tab with width 4. Existing single-line `if` statements are preserved,
multiline ones are not collapsed, and an empty line is inserted between checks.
Leave one blank line between method and function definitions
(`nl_after_func_body = 2`: two newlines).
For in-class definitions and single-line bodies,
`nl_after_func_body_class = 2` and `nl_after_func_body_one_liner = 2` are also set.
The profile is taken unchanged from the owner's `NaWServer` project. For a nested
single-line destructor, Uncrustify 0.83.0_f sometimes needs a second pass;
when porting existing code, run Apply twice, then Check.

From the repository root in PowerShell:

```powershell
.\uncrustify-check.cmd
.\uncrustify-apply.cmd --check
.\uncrustify-apply.cmd
.\uncrustify-apply.cmd --help
powershell -NoProfile -File tools/format_cpp.ps1 -Mode List
```

The CMD files are thin wrappers around the same PowerShell script. They work when invoked
by full path from another directory and on paths containing spaces. Unknown/extra
arguments exit with code 2 before processing files.
Check verifies, Apply modifies files, List prints the exact file list.
Git and Uncrustify are resolved via PATH; the binary can be set via `UNCRUSTIFY`
or `-FormatterPath` without recording a machine-specific path in the repository.
Only existing tracked C/C++ files are processed. Excluded:
`vendor`, `third_party`, `managed_components`, `node_modules`, `.pio`, `fonts`, `generated`,
and `SIG` at any level, generated contracts/catalogs, `assets.hpp`,
`sample_image.hpp`, and the third-party LilyGO `board.cpp` adaptation. A new file must first
be added to Git. Other languages are not formatted. No commits are created;
Apply does not create backup files or MD5 files. Exit code 0 — success, 1 — processing error
or Check differences, 2 — setup/version/config or wrapper argument error.
Check continues running after differences
and reports the total error count.

Install specifically Uncrustify 0.83.0_f and use PATH or the formatter path parameter.
Do not run apply without an owner request to format the sources.

The former `.clang-format` has been archived in ignored `local/clang-format-archive/`.
It is inactive. Do not run `clang-format` alongside the canonical profile.

Read this file before writing or formatting source code. The examples and
notes define formatting for the stated language and scope. The owner
may modify the reference samples; follow their edits. Formatting itself
must not change logic or names. Do not format the entire repository without an explicit request.

## Example 1: Declarations, Classes, and Headers

Scope: C++, declarations in project header files.

```cpp
#pragma once

#include <cstddef>
#include <cstdint>

namespace lvgl_cbor
{

	// The buffer is borrowed and must outlive the object.
	class MessageBuffer
	{
	public:
		MessageBuffer(std::uint8_t *storage, std::size_t capacity);

		bool append(const std::uint8_t *data, std::size_t size);
		std::size_t size() const;

	private:
		std::uint8_t *storage_;
		std::size_t capacity_;
		std::size_t size_ = 0;
	};

} // namespace lvgl_cbor
```

Notes (may be adjusted together with the sample):

- Indentation is a Tab character displayed as 4 spaces. Spaces are allowed for alignment within a line.
- Opening brace on a new line; `public`/`private` aligned with the class braces.
- Pointer and reference sigils next to the identifier: `const Request &request`, `std::uint8_t *data`.
- Do not align declarations into columns with extra spaces.

## Example 2: Functions, Conditions, and Line Wrapping

Scope: C++, function definitions and control flow statements.

```cpp
MessageBuffer::MessageBuffer(std::uint8_t *storage, std::size_t capacity)
  : storage_(storage), capacity_(capacity)
{
}

bool MessageBuffer::append(const std::uint8_t *data, std::size_t size)
{
	if(data == nullptr)
		return false;

	if(data == nullptr || storage_ == nullptr || size > capacity_ - size_)
	{
		return false;
	}

	for(std::size_t index = 0; index < size; ++index)
	{
		storage_[size_ + index] = data[index];
	}

	size_ += size;
	return true;
}

std::size_t MessageBuffer::size() const
{
	return size_;
}

// Wrapping a long call: one argument per line.
const bool published = publish_device_status(
	device_identifier,
	current_connection_count,
	available_memory_bytes,
	last_rejection_reason);
```

Notes:

- No space after `if`/`for`/`while`; no extra spaces inside parentheses.
- Spaces around operators.
- Space after each semicolon inside parentheses.
- `if`/`else`/`for`/`while` blocks use braces even for a single statement. For a simple condition and simple action, braces may be omitted as in the example above.
- One statement per line, except already-written single-line `if` statements with a simple action:
  preserve those. Do not collapse multiline `if` statements. Expand even short functions across multiple lines.
- Line length up to 120 characters. Wrap long calls as in the example.
- Separate logical steps with one blank line. Place a comment before the corresponding code.

These examples specify formatting only. They do not introduce new APIs or naming rules.
Preserve existing names and mandatory SDK identifiers.
For other languages, follow their local conventions. Do not carry this C++ style over automatically.
