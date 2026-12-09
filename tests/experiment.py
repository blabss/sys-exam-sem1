"""Run after dotnet build (Debug). Uses only the Python standard library."""
import argparse
import csv
import json
import os
import re
import subprocess
import sys
import tempfile
import time
import uuid
from contextlib import contextmanager
from pathlib import Path
from urllib.error import HTTPError
from urllib.request import Request, urlopen

ROOT = Path(__file__).resolve().parents[1]


@contextmanager
def service(name, **settings):
    dll = ROOT / "src" / name / "bin/Debug/net10.0" / (name + ".dll")
    with tempfile.TemporaryFile() as log:
        proc = subprocess.Popen(
            ["dotnet", str(dll), "--urls", "http://127.0.0.1:0"],
            stdout=log, stderr=subprocess.STDOUT, env={**os.environ, **settings},
        )
        try:
            for _ in range(200):
                output = os.pread(log.fileno(), 65536, 0).decode()
                match = re.search(r"Now listening on: (http://127\.0\.0\.1:\d+)", output)
                if match:
                    yield match[1]
                    break
                if proc.poll() is not None:
                    raise RuntimeError(output)
                time.sleep(.05)
            else:
                raise RuntimeError(f"{name} did not start")
        finally:
            proc.terminate()
            proc.wait(timeout=10)


def call(url, method="GET"):
    try:
        response = urlopen(Request(url, method=method), timeout=5)
    except HTTPError as error:
        response = error
    with response:
        raw = response.read()
        return response.status, json.loads(raw) if raw else None


@contextmanager
def local_pair(strategy):
    with tempfile.TemporaryDirectory() as tmp, service(
        "RecommendationService", DatabasePath=str(Path(tmp) / "products.db")
    ) as rec, service("CheckoutService", Strategy=strategy, RecommendationUrl=rec) as checkout:
        yield rec, checkout


@contextmanager
def compose_pair(strategy):
    # Separate project, random host ports, and a disposable volume for each run.
    project = "sys-exam-test-" + uuid.uuid4().hex[:12]
    env = {**os.environ, "STRATEGY": strategy, "CHECKOUT_PORT": "0", "RECOMMENDATION_PORT": "0"}

    def compose(*args):
        return subprocess.check_output(
            ["docker", "compose", "-p", project, "-f", str(ROOT / "compose.yaml"), *args],
            env=env, text=True,
        ).strip()

    def ready(name):
        address = "http://" + compose("port", name, "8080")
        for _ in range(100):
            try:
                if call(address + "/health")[0] == 200:
                    return address
            except OSError:
                pass
            time.sleep(.1)
        raise RuntimeError(f"{name} did not become ready")

    try:
        compose("up", "--build", "-d")
        rec = ready("recommendations")
        # A newly seeded database also has two rows. Check file identity as well.
        def db_identity():
            return compose("exec", "-T", "recommendations", "stat", "-c", "%d:%i",
                           "/data/recommendations.db")

        identity = db_identity()
        container = compose("ps", "-q", "recommendations")
        compose("up", "-d", "--force-recreate", "recommendations")
        rec = ready("recommendations")
        assert container != compose("ps", "-q", "recommendations")
        assert identity == db_identity()
        assert call(rec + "/recommendations")[1] == ["Kaffebønner", "Kaffefilter"]
        yield rec, ready("checkout")
    finally:
        compose("down", "-v", "--rmi", "local")


def run(strategy, writer, pair):
    with pair(strategy) as (rec, checkout):
        def check(phase, expected_status, expected_calls, fallback=False):
            before = call(rec + "/demo/count")[1]
            start = time.perf_counter()
            status, body = call(checkout + "/checkout")
            elapsed = round(1000 * (time.perf_counter() - start), 1)
            count = call(rec + "/demo/count")[1] - before
            writer.writerow([strategy, phase, status, elapsed, count])
            assert (status, count) == (expected_status, expected_calls), (phase, status, count)
            if status == 200:
                assert body["usedFallback"] is fallback
                assert body["recommendations"] == ([] if fallback else ["Kaffebønner", "Kaffefilter"])

        assert call(checkout + "/checkout")[0] == 200  # Warm up both processes.
        check("normal", 200, 1)
        assert call(rec + "/demo/slow/true", "PUT")[0] == 204
        protected = strategy == "protected"
        for i in range(1, 5):
            check(f"slow-{i}", 200 if protected else 504,
                  0 if protected and i > 1 else 2, protected)
        assert call(rec + "/demo/slow/false", "PUT")[0] == 204
        check("immediate-recovery", 200, 0 if protected else 1, protected)
        time.sleep(2.2)
        check("after-pause", 200, 1)
        check("normal-again", 200, 1)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--compose", action="store_true")
    args = parser.parse_args()
    writer = csv.writer(sys.stdout, lineterminator="\n")
    writer.writerow(["strategy", "phase", "http", "checkout_ms", "downstream_calls"])
    for mode in ("retry", "protected"):
        run(mode, writer, compose_pair if args.compose else local_pair)
