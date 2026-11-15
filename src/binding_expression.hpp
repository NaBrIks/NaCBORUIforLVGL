// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
#pragma once
#include "lvgl_cbor/data_registry.hpp"
#include <set>
namespace lvgl_cbor::detail
{
	struct BindingValue {
		bool known{};
		DataValue value;
	};
	// Borrowed synchronous callback: no std::function allocation on MCU per operation.
	struct BindingArguments {
		void *context;
		BindingValue (*read)(void *, size_t);
		template<class F> explicit BindingArguments(F &callback)
		  : context(&callback), read([](void *p, size_t index) {
			return (*static_cast<F *>(p))(index);
		}) {}
		BindingValue operator()(size_t index) const
		{
			return read(context, index);
		}

	};
	BindingValue evaluate_operation(const std::string &, size_t, BindingArguments,
	    std::string &);
	bool binding_path(const DataValue &, DataPath &, std::string &);
	bool validate_expression(const DataValue &, DataRegistry &, bool event, std::set<std::string> &,
	    std::string &);
	BindingValue evaluate_expression(const DataValue &, DataRegistry &, const DataValue *event,
	    std::string &);
} // namespace lvgl_cbor::detail
