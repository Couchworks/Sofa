#!/bin/sh
case "$1" in
  clone)
    shift
    while [ "${1#-}" != "$1" ]; do shift; done
    mkdir -p "$2/.git" && printf '# %s\n\nCloned by the stub of git.\n' "$1" > "$2/README.md"
    ;;
  config)
    [ "$2" = --file ] && touch "$3"
    ;;
  -C)
    [ "$3" = rev-parse ] && exit 1
    ;;
esac
exit 0
