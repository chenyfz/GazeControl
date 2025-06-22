import math
from typing import TYPE_CHECKING

from .data_structures import ScreenInfo

# Success is defined as the final gaze point being within this many degrees of the target center.
SUCCESS_THRESHOLD_DEGREES = 4.0

# --- Helper Functions ---
def calculate_distance_in_degrees(
    p1_pct: tuple[float, float], 
    p2_pct: tuple[float, float], 
    screen_info: ScreenInfo
) -> float:
    """
    Calculates the visual angle in degrees between two points on the screen.

    This implementation converts percentage coordinates to pixel coordinates first,
    then uses a pre-calculated pixels-per-degree value from the ScreenInfo.

    Args:
        p1_pct: The first point (x, y) as percentage of screen dimensions.
        p2_pct: The second point (x, y) as percentage of screen dimensions.
        screen_info: The ScreenInfo object containing display metrics.

    Returns:
        The distance between the two points in degrees of visual angle.
        
    Raises:
        ValueError: If px_per_degree or screen dimensions are not available.
    """
    if not all([screen_info, 
                screen_info.px_per_degree, 
                screen_info.width_px, 
                screen_info.height_px]):
        raise ValueError("ScreenInfo must be complete to calculate angular distance.")

    # Convert percentage coordinates to pixel coordinates
    p1_px = (p1_pct[0] * screen_info.width_px, p1_pct[1] * screen_info.height_px)
    p2_px = (p2_pct[0] * screen_info.width_px, p2_pct[1] * screen_info.height_px)

    dx_px = p1_px[0] - p2_px[0]
    dy_px = p1_px[1] - p2_px[1]
    
    dist_px = math.sqrt(dx_px**2 + dy_px**2)
    
    dist_deg = dist_px / screen_info.px_per_degree
    return dist_deg 