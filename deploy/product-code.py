#!/usr/bin/env python3
"""Leitet den MSI-ProductCode aus der Versionsnummer ab.

Pro Version stabil, zwischen Versionen verschieden: nur so bleibt der
Deinstallationsbefehl dokumentierbar und ein Major Upgrade trotzdem moeglich.
Wird von build.sh und von der Release-Pipeline benutzt, damit lokal und in
GitHub Actions derselbe Code herauskommt.
"""
import sys
import uuid

NAMESPACE = uuid.UUID("15006AD4-8CDF-4B91-B9E3-7972E630E10A")


def product_code(version: str) -> str:
    return "{" + str(uuid.uuid5(NAMESPACE, "IntelligentClipboard " + version)).upper() + "}"


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("Aufruf: product-code.py <Version>")
    print(product_code(sys.argv[1]))
