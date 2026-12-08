#!/bin/bash
c() { gh issue close $1 --comment "Fait dans $2, validé en revue et fusionné dans anniversary-edition (d76afcfa, #408)." >/dev/null 2>&1 && echo -n "$1 " || echo "FAIL $1"; }
for n in 238 239 240 241 242 245 246 247 248 249 251 255 256 262 263 264; do c $n 278d004a; done
for n in 257 361 366 367 368 371 372 373 374 375 376 377 378; do c $n 4cfd02ff; done
for n in 269 274 275 276 277 278 281 282 288; do c $n d0c06918; done
for n in 283 284 285 286 287 336 352 354 355 356 357 358 359 362 363 364 365 379 380 381 382 383 388 389; do c $n d76afcfa; done
echo
