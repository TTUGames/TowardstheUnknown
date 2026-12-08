#!/bin/bash
c() { gh issue close $1 --comment "Fait dans $2, validé en revue et fusionné dans anniversary-edition (3951881d, #407)." >/dev/null 2>&1 && echo -n "$1 " || echo "FAIL $1"; }
for n in 221 370 391 390; do c $n 42aac2f9; done
for n in 216 217 301 302 305 316 317 318 319 320 326 349; do c $n 9155fef1; done
for n in 312 303 289 290 291 292 293 294 295 296 297 298 299 300 218 219 243 328 385 386 387 384 313 308 307 346 345 344 343 342 338 333 341 340 347 325; do c $n 3dedefd7; done
for n in 235 211 213 309 310 311 314 315 321 322 323 324 327 329 332 334 335 337 348 350 351 353; do c $n fab13039; done
for n in 220 222 223 224 225 231 233 236 237 259 260; do c $n 630bb777; done
c 306 "3dedefd7, et l'Originale l'a aussi depuis 3951881d"
c 330 "fab13039, étendu à l'Originale par 3951881d"
c 226 "630bb777 ; la description de l'ennemi au survol est retirée par 3951881d"
echo
