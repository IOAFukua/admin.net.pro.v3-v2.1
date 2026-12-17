#!/bin/bash
git add .
git commit -m "$1"
git push origin v2.1
git push hans v2.1