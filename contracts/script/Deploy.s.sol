// SPDX-License-Identifier: MIT
pragma solidity ^0.8.20;

import "forge-std/Script.sol";
import "../src/HashRegistry.sol";

contract DeployHashRegistry is Script {
    function run() external {
        uint256 deployerPrivateKey = vm.envUint("PRIVATE_KEY");
        vm.startBroadcast(deployerPrivateKey);

        HashRegistry registry = new HashRegistry();
        console.log("HashRegistry deployed at:", address(registry));

        vm.stopBroadcast();
    }
}
