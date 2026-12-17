- v1.91
  - Adds new parameter `attempts` to `locations_add` and `locations_restore` commands.
  - Fixes terrain operations not handling new snow timestamp. Thanks JPValheim!
  - Fixes handling of EWD location clones and blueprint locations. Thanks JPValheim!
  - Fixes `locations_add` spawning already existing unplaced locations that it didn't spawn itself. Thanks JPValheim!
  - Fixes locations_remove force using stale safe zones. Thanks Zeall!
  - Fixes missing argument check of location_register and time commands. Thanks Zeall!
  - Fixes upgrade onions not running. Thanks Zeall!

- v1.90
  - Fixes location IDs working without Expand World Data mod (which removes invalid locations).
  - Fixes `location_register` and `location_unregister` commands to also set relevant caches. Thanks JPValheim!
  - Fixes `vegetation_add` and `vegetation_reset` commands missing proper error handling. Thanks JPValheim!

- v1.89
  - Fixes unused and missing parameters in the command autocomplete. Thanks Zeall!
  - Fixes `locations_list id=` not working. Thanks Zeall!
  - Fixes `objects_count count=` not working. Thanks Zeall!
  - Fixes `location_unregister pos=` not working. Thanks Zeall!
  - Fixes errors missing for many missing or empty values. Thanks Zeall!
  - Fixes unauthorized message showing every time the console is opened (when not admin). Thanks Zeall!
  - Fixes `print=`, `filter=` and `data=` not working with a numeric data key. Thanks Zeall!
  - Fixes location resets causing nearby locations to slightly sink on single player. Thanks JPValheim!
  - Fixes zone operation clean up in some cases unloading nearby zones. Thanks JPValheim!
  - Fixes progress not always being printed for longer operations.
  - Fixes location and vegetation ID sync issues (shared code with SDC and EWD). Thanks JPValheim!

- v1.88
  - Fixed for the new update.

- v1.87
  - Adds new command `locations_restore` to move locations to the places they would have in a fresh world.
  - Adds new commands `events_list` and `events_remove` to manage persistent events.
  - Adds support for setting custom pin type. Thanks Zeall!
  - Adds `explored` parameter to only target explored or unexplored zones. Thanks Zeall!
  - Improves `log` parameter handling. Thanks Zeall!
  - Improves operation output. Thanks Zeall!
  - Changes `clean_ungenerated` command to `prune_savesystem` which also removes persistent events. No longer part of `world_clean`.
  - Changes `zones_reset` command to also remove persistent events that touch the reseted zones.
  - Fixes start hint showing after each operation. Now only shows once. Thanks Zeall!
  - Fixes error caused by `start` command if no operations are queued. Thanks Zeall!
  - Fixes `locations_remove` command showing pins when `start` was used. Thanks Zeall!
  - Fixes `clean_stands` command leaving visual remnants after cleaning. Thanks Zeall!

- v1.86
  - Fixes `clean_duplicates` command ignoring most filter parameters. Thanks Zeall!
  - Fixes `pos` parameter not using player coordinates when used without coordinates. Thanks Zeall!
