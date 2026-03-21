// SPDX-License-Identifier: MIT
pragma solidity ^0.8.20;

contract HashRegistry {
    struct Record {
        uint256 timestamp;
        address registrant;
    }

    mapping(bytes32 => Record) public records;

    event HashRegistered(
        bytes32 indexed hash,
        uint256 timestamp,
        address indexed registrant
    );

    function registerHash(bytes32 hash) external {
        require(records[hash].timestamp == 0, "Hash already registered");
        records[hash] = Record(block.timestamp, msg.sender);
        emit HashRegistered(hash, block.timestamp, msg.sender);
    }

    function registerBatch(bytes32[] calldata hashes) external {
        require(hashes.length <= 100, "Batch too large");
        for (uint256 i = 0; i < hashes.length; i++) {
            if (records[hashes[i]].timestamp == 0) {
                records[hashes[i]] = Record(block.timestamp, msg.sender);
                emit HashRegistered(hashes[i], block.timestamp, msg.sender);
            }
        }
    }

    function verifyHash(bytes32 hash)
        external
        view
        returns (
            bool exists,
            uint256 timestamp,
            address registrant
        )
    {
        Record memory r = records[hash];
        return (r.timestamp != 0, r.timestamp, r.registrant);
    }
}
