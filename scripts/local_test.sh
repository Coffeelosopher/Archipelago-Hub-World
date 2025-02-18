#!/usr/bin/env bash

source ./scripts/local_find_unity.sh
UNITY_DIR=.

set -x

TEST_TYPE=NUNIT TEST_PLATFORM=editmode ./ci/test.sh
TEST_TYPE=NUNIT TEST_PLATFORM=playmode ./ci/test.sh
