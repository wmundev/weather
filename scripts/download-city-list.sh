#!/bin/sh
# Downloads the OpenWeatherMap city list to weather-backend/Assets/city.list.json, which GET /city/all reads.
# The file is about 40 MB and gitignored, so the deploy workflow runs this before publishing. A local API
# downloads it by itself (CityListDownloadService). Needs curl, gzip and jq.
#
# Exits non-zero, leaving any existing file alone, unless the download is complete and usable: OpenWeatherMap
# publishes no checksum and may update the file at any time, so the content itself is checked.
set -e

cd "$(dirname "$0")/.."

# Also CityList:DownloadUrl in weather-backend/appsettings.Development.json.
url="https://bulk.openweathermap.org/sample/city.list.json.gz"
target="weather-backend/Assets/city.list.json"

mkdir -p "$(dirname "$target")"
workdir=$(mktemp -d)
trap 'rm -rf "$workdir"' EXIT

# --proto also covers redirects, so the download can never fall back to plain HTTP.
curl --fail --silent --show-error --proto '=https' --location --retry 5 --retry-all-errors --connect-timeout 10 --max-time 120 \
  --output "$workdir/city.list.json.gz" "$url"
gzip -dc "$workdir/city.list.json.gz" > "$workdir/city.list.json"

# Every field weather_domain.Entities.City requires, on every entry: the app parses the file in one go, so a
# single bad entry would lose the whole list. The counts catch a truncated or placeholder file.
if ! jq --exit-status '
    type == "array"
    and length > 100000
    and (map(select(.country == "AU")) | length) > 1000
    and all(.[];
      (.id | type == "number" and . == floor)
      and (.name | type == "string")
      and (.state | type == "string")
      and (.country | type == "string")
      and (.coord.lon | type == "number")
      and (.coord.lat | type == "number"))
  ' "$workdir/city.list.json" > /dev/null; then
  echo "download-city-list: the file from $url is not a usable city list." >&2
  exit 1
fi

mv "$workdir/city.list.json" "$target"
echo "download-city-list: wrote $target"
