// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
#pragma once
#include "binding_expression.hpp"
#include "lvgl_cbor/format_registry.hpp"
namespace lvgl_cbor::detail
{
	struct UpdateProgram {
		std::vector<uint8_t> bytes;
		bool load(const CborValue &, DataRegistry &, const FormatRegistry &, const FormatRegistry *,
		    std::set<std::string> &, std::string &);
		BindingValue evaluate(DataRegistry &, const FormatRegistry &, const FormatRegistry *, std::string &) const;
	};
}
