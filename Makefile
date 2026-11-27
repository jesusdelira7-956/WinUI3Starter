.PHONY: verify build publish run lint clean

verify:
	pwsh -File ./tasks.ps1 verify

build:
	pwsh -File ./tasks.ps1 build

publish:
	pwsh -File ./tasks.ps1 publish

run:
	pwsh -File ./tasks.ps1 run

lint:
	pwsh -File ./tasks.ps1 lint

clean:
	pwsh -File ./tasks.ps1 clean
