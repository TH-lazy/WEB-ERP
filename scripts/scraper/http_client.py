from __future__ import annotations

import asyncio
import random
from typing import Any

import httpx

DEFAULT_HEADERS = {
    "User-Agent": (
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) "
        "AppleWebKit/537.36 (KHTML, like Gecko) "
        "Chrome/126.0.0.0 Safari/537.36"
    ),
    "Accept": "text/html,application/xhtml+xml,application/xml;q=0.9,application/json,*/*;q=0.8",
    "Accept-Language": "vi-VN,vi;q=0.9,en-US;q=0.8,en;q=0.7",
}


class PoliteHttpClient:
    """Async HTTP client with bounded concurrency, polite jitter delay, and retry backoff."""

    def __init__(
        self,
        concurrency: int = 6,
        delay_range: tuple[float, float] = (0.08, 0.22),
        timeout: float = 15.0,
        retries: int = 2,
    ) -> None:
        self._sem = asyncio.Semaphore(max(1, concurrency))
        self._delay_range = delay_range
        self._retries = retries
        self._client = httpx.AsyncClient(
            headers=DEFAULT_HEADERS,
            timeout=httpx.Timeout(timeout),
            follow_redirects=True,
            limits=httpx.Limits(max_connections=max(10, concurrency * 2)),
        )

    async def __aenter__(self) -> PoliteHttpClient:
        return self

    async def __aexit__(self, *args: Any) -> None:
        await self.close()

    async def close(self) -> None:
        await self._client.aclose()

    async def _request(self, url: str) -> httpx.Response | None:
        async with self._sem:
            for attempt in range(self._retries + 1):
                if self._delay_range[1] > 0:
                    await asyncio.sleep(random.uniform(*self._delay_range))
                try:
                    resp = await self._client.get(url)
                    if resp.status_code == 200:
                        return resp
                    if resp.status_code in (429, 500, 502, 503, 504) and attempt < self._retries:
                        await asyncio.sleep(1.2 * (attempt + 1))
                        continue
                    return None
                except (httpx.HTTPError, asyncio.TimeoutError):
                    if attempt < self._retries:
                        await asyncio.sleep(1.0 * (attempt + 1))
                        continue
                    return None
        return None

    async def get_text(self, url: str) -> str | None:
        resp = await self._request(url)
        if resp is None:
            return None
        return resp.text

    async def get_json(self, url: str) -> Any | None:
        resp = await self._request(url)
        if resp is None:
            return None
        try:
            return resp.json()
        except ValueError:
            return None
