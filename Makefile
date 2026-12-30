.PHONY: help build ios android
.NOTPARALLEL:

help:
	@echo 'make build ios          更新 Xcode 工程，在 Xcode 里按 ⌘R 运行'
	@echo 'make build android      生成 Android APK'
	@echo 'make build ios android  依次构建两个平台'

build:
ifeq ($(filter ios android,$(MAKECMDGOALS)),)
	@echo '请指定构建平台，例如 make build ios 或 make build android' >&2
	@exit 2
else
	@:
endif

ios android:
	@python3 -u BlazeRushUnity/Tools/build.py $@
