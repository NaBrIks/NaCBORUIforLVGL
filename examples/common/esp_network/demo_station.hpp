// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
#pragma once

#include <NaWFstore/EspIdfWifiDriver.hpp>
#include <NaWFstore/NvsProfileStore.hpp>
#include "esp_log.h"

static_assert(NAWFSTORE_MAX_PROFILES == 5, "The ESP32 demos share a five-profile addition limit");

class DemoStation
{
public:
	bool start(const char *tag, const char *ssid, const char *password, void (*mark)(const char *) = nullptr)
	{
		const auto result = esp_event_loop_create_default();
		if(result != ESP_OK && result != ESP_ERR_INVALID_STATE)
		{
			ESP_LOGW(tag, "Wi-Fi event loop unavailable: %s", esp_err_to_name(result));
			return false;
		}

		std::string error;
		if(!driver_.initialize(error))
		{
			ESP_LOGW(tag, "Wi-Fi driver startup failed");
			return false;
		}

		if(mark) mark("wifi_initialized");

		NaWFstore::Config bootstrap;
		bootstrap.startup_enabled = true;
		bootstrap.startup_window_seconds = 0;
		if(*ssid) bootstrap.profiles.push_back({1, ssid, password, 0, true});

		if(!manager_.initialize(bootstrap, error))
		{
			ESP_LOGW(tag, "Wi-Fi profile startup failed");
			return false;
		}

		started_ = true;
		if(mark) mark("wifi_started");

		return true;
	}

	bool poll()
	{
		const auto now = clock_.milliseconds();
		if(!started_ || now < next_poll_) return false;

		next_poll_ = now + 50;
		manager_.poll();
		link_ = driver_.snapshot();
		return true;
	}

	const NaWFstore::DriverStatus &link() const
	{
		return link_;
	}

	bool has_profiles() const
	{
		return !manager_.config().profiles.empty();
	}

	uint32_t ipv4() const
	{
		return link_.connected ? esp_ip4addr_aton(link_.ip.c_str()) : 0;
	}

private:
	NaWFstore::NvsProfileStore store_;
	NaWFstore::EspIdfWifiDriver driver_;
	NaWFstore::EspClock clock_;
	NaWFstore::Manager manager_{store_, driver_, clock_, NaWFstore::StartupPolicy::application};
	NaWFstore::DriverStatus link_;
	uint64_t next_poll_{};
	bool started_{};
};
